using System;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Extensions.DependencyInjection;
using DatabaseBackupRestoreTool.Business.Interfaces;
using DatabaseBackupRestoreTool.Business.Validators;
using DatabaseBackupRestoreTool.Common.Configuration;
using DatabaseBackupRestoreTool.Common.Constants;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;
using DatabaseBackupRestoreTool.UI.Forms;
using DatabaseBackupRestoreTool.UI.Infrastructure;

namespace DatabaseBackupRestoreTool.UI
{
    /// <summary>
    /// Application entry point. Start-up order:
    /// 1. Load and validate configuration  2. Create local folders  3. Enforce single instance
    /// 4. Start logging  5. Build the DI container  6. Install global exception handlers  7. Show the main window.
    /// Command-line options (run once by an administrator, then the tool exits):
    /// <c>/protect-config</c> encrypts the &lt;connectionStrings&gt; section of the configuration file with Windows DPAPI;
    /// <c>/unprotect-config</c> decrypts it again (to edit the connection string).
    /// </summary>
    internal static class Program
    {
        private const int ExitOk = 0;
        private const int ExitConfigurationError = 1;
        private const int ExitAlreadyRunning = 2;
        private const int ExitStartupFailure = 3;
        private const int ExitCommandFailed = 4;

        private static IAppLogger _logger;
        private static Serilog.Core.Logger _rootLogger;

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            int? commandResult = RunCommandLine(args);
            if (commandResult.HasValue)
            {
                return commandResult.Value;
            }

            // GitHub and modern SQL Server endpoints require TLS 1.2+; do not rely on OS defaults.
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            // 1. Configuration
            AppSettings settings;
            try
            {
                settings = AppConfigSettingsProvider.FromConfigurationFile().Load();
            }
            catch (Exception ex)
            {
                ShowStartupError("The configuration file could not be read.", ex.Message);
                return ExitConfigurationError;
            }

            ValidationResult validation = new AppSettingsValidator().Validate(settings);
            if (!validation.IsValid)
            {
                ShowStartupError("The configuration file contains errors:",
                    string.Join(Environment.NewLine, validation.Errors.Select(e => "• " + e)));
                return ExitConfigurationError;
            }

            // 2. Local folders
            try
            {
                AppDirectoryInitializer.EnsureCreated(settings);
            }
            catch (Exception ex)
            {
                ShowStartupError("The application data folders could not be created.", ex.Message);
                return ExitStartupFailure;
            }

            // 3. Single instance (prevents two windows running scripts against the same database)
            Mutex instanceMutex = null;
            try
            {
                if (!settings.AllowMultipleInstances)
                {
                    bool createdNew;
                    instanceMutex = new Mutex(true, AppConstants.SingleInstanceMutexName, out createdNew);
                    if (!createdNew)
                    {
                        MessageBox.Show(AppConstants.ApplicationName + " is already running in this Windows session.",
                            AppConstants.ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                        instanceMutex.Dispose();
                        return ExitAlreadyRunning;
                    }
                }

                return Run(settings, validation);
            }
            finally
            {
                if (instanceMutex != null)
                {
                    try
                    {
                        instanceMutex.ReleaseMutex();
                    }
                    catch (ApplicationException)
                    {
                        // Not owned (should not happen); ignore on shutdown.
                    }

                    instanceMutex.Dispose();
                }
            }
        }

        private static int Run(AppSettings settings, ValidationResult validation)
        {
            // 4. Logging
            AppRuntimeInfo runtime = AppRuntimeInfo.CreateForCurrentProcess(Assembly.GetExecutingAssembly());
            var logStore = new InMemoryLogSink();
            Serilog.Core.Logger rootLogger = LoggingBootstrapper.CreateLogger(settings, runtime, logStore);
            _rootLogger = rootLogger;
            _logger = new SerilogAppLogger(rootLogger, SensitiveDataMasker.Instance).ForContext("Program");

            _logger.Information("{Application} {Version} starting on {Machine} as {User} (.NET {DotNet}, {Architecture})",
                AppConstants.ApplicationName, runtime.Version, Environment.MachineName, Environment.UserName,
                EnvironmentInfo.GetDotNetFrameworkVersion(), EnvironmentInfo.GetProcessArchitecture());
            _logger.Information("Data folder: {DataFolder}", settings.DataRootFolder);
            ErrorReporter.Configure(_logger, SensitiveDataMasker.Instance, runtime.Version, settings.LogsFolder);
            foreach (string warning in validation.Warnings)
            {
                _logger.Warning("Configuration warning: {Warning}", warning);
            }

            // 6. Global exception handling (installed before any form is created)
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;

            // 5. Dependency injection
            ServiceProvider services = null;
            try
            {
                services = CompositionRoot.Build(settings, runtime, rootLogger, logStore);
                var audit = services.GetRequiredService<IAuditService>();
                Task.Run(() => audit.RecordAsync(AuditCategories.Application, "ApplicationStarted", AuditOutcomes.Info,
                    "Version " + runtime.Version));

                // Read the user's role in the background; pages are disabled until it is known (services wait for it).
                var authorization = services.GetRequiredService<IAuthorizationService>();
                Task.Run(() => authorization.RefreshAsync(CancellationToken.None));

                // 7. Main window
                MainForm mainForm = services.GetRequiredService<MainForm>();
                Application.Run(mainForm);

                audit.RecordAsync(AuditCategories.Application, "ApplicationExited", AuditOutcomes.Info)
                    .Wait(TimeSpan.FromSeconds(3));
                _logger.Information("Application exited normally");
                return ExitOk;
            }
            catch (Exception ex)
            {
                _logger.Fatal(ex, "Application start-up failed");
                ShowStartupError("The application could not start.", ex.Message);
                return ExitStartupFailure;
            }
            finally
            {
                if (services != null)
                {
                    services.Dispose();
                }

                rootLogger.Dispose();
            }
        }

        private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            // UI-thread exception: log it with an error ID, tell the user, keep the application running.
            ErrorReporter.Report("Unexpected error", e.Exception, isFatal: false);
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            // Background-thread exception: the CLR terminates the process after this handler.
            ErrorReporter.Report("Fatal error", e.ExceptionObject as Exception, isFatal: true);
            if (_rootLogger != null)
            {
                _rootLogger.Dispose(); // flushes pending log events before the process terminates
            }
        }

        private static void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            if (_logger != null)
            {
                _logger.Error(e.Exception, "Unobserved task exception");
            }

            e.SetObserved();
        }

        /// <summary>Handles the administrative command-line options; null when the application should start normally.</summary>
        private static int? RunCommandLine(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                return null;
            }

            string option = args[0].Trim().TrimStart('/', '-').ToLowerInvariant();
            bool protect;
            if (option == "protect-config")
            {
                protect = true;
            }
            else if (option == "unprotect-config")
            {
                protect = false;
            }
            else
            {
                MessageBox.Show("Unknown option: " + args[0] + Environment.NewLine + Environment.NewLine
                                + "Options:" + Environment.NewLine
                                + "  /protect-config      encrypt the connection strings of the configuration file (Windows DPAPI)" + Environment.NewLine
                                + "  /unprotect-config    decrypt them again to edit the file",
                    AppConstants.ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return ExitCommandFailed;
            }

            try
            {
                string result = ConfigurationProtection.SetConnectionStringsProtection(Assembly.GetExecutingAssembly().Location, protect);
                MessageBox.Show(result + (protect ? Environment.NewLine + Environment.NewLine + "The file can only be decrypted on this computer." : string.Empty),
                    AppConstants.ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return ExitOk;
            }
            catch (Exception ex)
            {
                MessageBox.Show("The configuration file could not be " + (protect ? "encrypted" : "decrypted") + "." + Environment.NewLine + Environment.NewLine
                                + SensitiveDataMasker.Instance.Mask(ex.Message) + Environment.NewLine + Environment.NewLine
                                + "Run the command from an elevated command prompt when the tool is installed under Program Files.",
                    AppConstants.ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return ExitCommandFailed;
            }
        }

        private static void ShowStartupError(string message, string details)
        {
            MessageBox.Show(message + Environment.NewLine + Environment.NewLine + SensitiveDataMasker.Instance.Mask(details),
                AppConstants.ApplicationName + " - Start-up error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
