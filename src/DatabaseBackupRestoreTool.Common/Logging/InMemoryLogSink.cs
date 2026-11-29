using System;
using System.Collections.Generic;
using System.IO;
using Serilog.Core;
using Serilog.Events;
using Serilog.Parsing;
using DatabaseBackupRestoreTool.Common.Constants;

namespace DatabaseBackupRestoreTool.Common.Logging
{
    /// <summary>
    /// Serilog sink that keeps the most recent log entries in a bounded, thread-safe ring buffer
    /// and notifies subscribers (the dashboard activity grid and log viewers).
    /// </summary>
    public sealed class InMemoryLogSink : ILogEventSink, ILogEntryStore
    {
        private readonly object _sync = new object();
        private readonly Queue<LogEntry> _entries;
        private readonly int _capacity;

        public InMemoryLogSink(int capacity = AppConstants.InMemoryLogCapacity)
        {
            _capacity = capacity < 1 ? 1 : capacity;
            _entries = new Queue<LogEntry>(_capacity);
        }

        public event EventHandler<LogEntry> EntryAdded;

        public void Emit(LogEvent logEvent)
        {
            if (logEvent == null)
            {
                return;
            }

            var entry = new LogEntry(
                logEvent.Timestamp.LocalDateTime,
                logEvent.Level.ToString(),
                GetShortSource(logEvent),
                RenderPlain(logEvent),
                logEvent.Exception == null ? null : logEvent.Exception.Message);

            lock (_sync)
            {
                if (_entries.Count >= _capacity)
                {
                    _entries.Dequeue();
                }

                _entries.Enqueue(entry);
            }

            EventHandler<LogEntry> handler = EntryAdded;
            if (handler != null)
            {
                try
                {
                    handler(this, entry);
                }
                catch (Exception)
                {
                    // A failing UI subscriber must never break logging.
                }
            }
        }

        public IReadOnlyList<LogEntry> GetEntries()
        {
            lock (_sync)
            {
                return _entries.ToArray();
            }
        }

        /// <summary>Renders the message without the quotes Serilog adds around string values.</summary>
        private static string RenderPlain(LogEvent logEvent)
        {
            using (var writer = new StringWriter())
            {
                foreach (MessageTemplateToken token in logEvent.MessageTemplate.Tokens)
                {
                    var property = token as PropertyToken;
                    LogEventPropertyValue value;
                    if (property != null
                        && logEvent.Properties.TryGetValue(property.PropertyName, out value)
                        && value is ScalarValue
                        && ((ScalarValue)value).Value is string)
                    {
                        writer.Write((string)((ScalarValue)value).Value);
                    }
                    else
                    {
                        token.Render(logEvent.Properties, writer);
                    }
                }

                return writer.ToString();
            }
        }

        private static string GetShortSource(LogEvent logEvent)
        {
            LogEventPropertyValue value;
            if (!logEvent.Properties.TryGetValue(Serilog.Core.Constants.SourceContextPropertyName, out value))
            {
                return "App";
            }

            var scalar = value as ScalarValue;
            string source = scalar == null ? null : scalar.Value as string;
            if (string.IsNullOrEmpty(source))
            {
                return "App";
            }

            int lastDot = source.LastIndexOf('.');
            return lastDot >= 0 && lastDot < source.Length - 1 ? source.Substring(lastDot + 1) : source;
        }
    }
}
