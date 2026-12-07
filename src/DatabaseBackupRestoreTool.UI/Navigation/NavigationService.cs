using System;
using System.Collections.Generic;
using System.Windows.Forms;
using DatabaseBackupRestoreTool.Common.Helpers;
using DatabaseBackupRestoreTool.Common.Logging;

namespace DatabaseBackupRestoreTool.UI.Navigation
{
    /// <summary>
    /// Hosts module forms inside the main window (TopLevel = false, docked fill). Each page is created
    /// once and kept, so its state (selected scripts, running execution) survives navigation.
    /// </summary>
    public sealed class NavigationService : INavigationService
    {
        private readonly IModuleFormFactory _factory;
        private readonly IAppLogger _logger;
        private readonly Dictionary<AppModule, Form> _pages = new Dictionary<AppModule, Form>();
        private Control _host;

        public NavigationService(IModuleFormFactory factory, IAppLogger logger)
        {
            _factory = Guard.NotNull(factory, nameof(factory));
            _logger = Guard.NotNull(logger, nameof(logger)).ForContext<NavigationService>();
        }

        public event EventHandler<NavigatedEventArgs> Navigated;

        public AppModule? Current { get; private set; }

        public void AttachHost(Control host)
        {
            _host = Guard.NotNull(host, nameof(host));
        }

        public bool NavigateTo(AppModule module)
        {
            return NavigateTo(module, null);
        }

        public bool NavigateTo(AppModule module, ModuleRequest request)
        {
            if (_host == null)
            {
                throw new InvalidOperationException("AttachHost must be called before navigating.");
            }

            if (Current == module)
            {
                Deliver(_pages[module], request);
                RefreshCurrent();
                return true;
            }

            Form currentPage;
            if (Current.HasValue && _pages.TryGetValue(Current.Value, out currentPage))
            {
                var leaving = currentPage as IModulePage;
                if (leaving != null && !leaving.CanNavigateAway())
                {
                    _logger.Information("Navigation from {From} to {To} was blocked by the current page", Current.Value, module);
                    return false;
                }
            }

            Form page = GetOrCreatePage(module);
            _host.SuspendLayout();
            try
            {
                foreach (KeyValuePair<AppModule, Form> entry in _pages)
                {
                    if (entry.Key != module)
                    {
                        entry.Value.Visible = false;
                    }
                }

                page.Visible = true;
                page.BringToFront();
            }
            finally
            {
                _host.ResumeLayout(true);
            }

            Current = module;
            _logger.Debug("Navigated to {Module}", module);
            Deliver(page, request);

            var modulePage = page as IModulePage;
            if (modulePage != null)
            {
                modulePage.OnNavigatedTo();
            }

            EventHandler<NavigatedEventArgs> handler = Navigated;
            if (handler != null)
            {
                handler(this, new NavigatedEventArgs(ModuleCatalog.Get(module)));
            }

            return true;
        }

        public void RefreshCurrent()
        {
            Form page;
            if (Current.HasValue && _pages.TryGetValue(Current.Value, out page))
            {
                var modulePage = page as IModulePage;
                if (modulePage != null)
                {
                    modulePage.OnNavigatedTo();
                }
            }
        }

        private void Deliver(Form page, ModuleRequest request)
        {
            var target = page as IModuleRequestTarget;
            if (request == null)
            {
                return;
            }

            if (target == null)
            {
                _logger.Warning("The page {Page} does not accept a {Request}", page.GetType().Name, request.GetType().Name);
                return;
            }

            target.Accept(request);
        }

        private Form GetOrCreatePage(AppModule module)
        {
            Form page;
            if (_pages.TryGetValue(module, out page) && !page.IsDisposed)
            {
                return page;
            }

            page = _factory.Create(module);
            page.TopLevel = false;
            page.FormBorderStyle = FormBorderStyle.None;
            page.ShowInTaskbar = false;
            page.Dock = DockStyle.Fill;
            page.Visible = false;
            _host.Controls.Add(page);
            _pages[module] = page;
            return page;
        }
    }
}
