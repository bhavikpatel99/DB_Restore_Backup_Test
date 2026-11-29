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
    /// </summary>
    internal static class Program
    {
        private const int ExitOk = 0;
        private const int ExitConfigurationError = 1;
        private const int ExitAlreadyRunning = 2;
        private const int ExitStartupFailure = 3;

        private static IAppLogger _logger;
        private static Serilog.Core.Logger _rootLogger;
        private static string _logsFolder;

        [STAThread]
        private static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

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
            _logsFolder = settings.LogsFolder;

            _logger.Information("{Application} {Version} starting on {Machine} as {User} (.NET {DotNet}, {Architecture})",
                AppConstants.ApplicationName, runtime.Version, Environment.MachineName, Environment.UserName,
                EnvironmentInfo.GetDotNetFrameworkVersion(), EnvironmentInfo.GetProcessArchitecture());
            _logger.Information("Data folder: {DataFolder}", settings.DataRootFolder);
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
            // UI-thread exception: log it, tell the user, keep the application running.
            if (_logger != null)
            {
                _logger.Error(e.Exception, "Unhandled UI exception");
            }

            MessageBox.Show(
                "An unexpected error occurred. The application will continue, but the last action may not have completed."
                + Environment.NewLine + Environment.NewLine
                + SensitiveDataMasker.Instance.Mask(e.Exception.Message)
                + Environment.NewLine + Environment.NewLine
                + "Details were written to the log folder:" + Environment.NewLine + _logsFolder,
                AppConstants.ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            // Background-thread exception: the CLR terminates the process after this handler.
            var exception = e.ExceptionObject as Exception;
            if (_logger != null)
            {
                _logger.Fatal(exception, "Unhandled exception - the application will close");
            }

            if (_rootLogger != null)
            {
                _rootLogger.Dispose(); // flushes pending log events before the process terminates
            }

            try
            {
                MessageBox.Show(
                    "A fatal error occurred and the application must close." + Environment.NewLine + Environment.NewLine
                    + (exception == null ? string.Empty : SensitiveDataMasker.Instance.Mask(exception.Message))
                    + Environment.NewLine + Environment.NewLine + "Details were written to:" + Environment.NewLine + _logsFolder,
                    AppConstants.ApplicationName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception)
            {
                // Showing UI may be impossible in this state; the log entry is what matters.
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

        private static void ShowStartupError(string message, string details)
        {
            MessageBox.Show(message + Environment.NewLine + Environment.NewLine + SensitiveDataMasker.Instance.Mask(details),
                AppConstants.ApplicationName + " - Start-up error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
