using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using DatabaseBackupRestoreTool.Common.Models;
using ExcelDataReader;

namespace DatabaseBackupRestoreTool.Data.Import
{
    /// <summary>
    /// Excel workbooks: .xlsx (Office Open XML) and .xls (Excel 97-2003), read with ExcelDataReader. Values keep their
    /// Excel type: numbers (double), dates (DateTime), booleans and text. Formulas give their last calculated value.
    /// Completely empty rows are skipped. Streams the worksheet.
    /// </summary>
    public sealed class ExcelImportReader : ImportRowReaderBase
    {
        private readonly Stream _stream;
        private readonly IExcelDataReader _reader;
        private object[] _pending;
        private int _pendingRow;
        private int _excelRow;
        private bool _end;

        public ExcelImportReader(ImportFileOptions options)
            : base(options)
        {
            _stream = new FileStream(options.FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16);
            try
            {
                _reader = ExcelReaderFactory.CreateReader(_stream);
            }
            catch (Exception ex) when (!(ex is OutOfMemoryException))
            {
                _stream.Dispose();
                string message = ex.GetType().Name.IndexOf("Password", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "The workbook is password-protected. Save an unprotected copy and import that."
                    : "The file is not an Excel workbook that can be read (" + ex.Message + "). Save it again as .xlsx in Excel.";
                throw new ImportFileException(message, ex);
            }

            var sheets = new List<string>();
            do
            {
                sheets.Add(_reader.Name ?? ("Sheet" + (sheets.Count + 1).ToString(CultureInfo.InvariantCulture)));
            }
            while (_reader.NextResult());

            Choices = sheets;
            _reader.Reset();
            string sheet = options.SheetName;
            int index = 0;
            if (!string.IsNullOrEmpty(sheet))
            {
                index = sheets.FindIndex(s => string.Equals(s, sheet, StringComparison.OrdinalIgnoreCase));
                if (index < 0)
                {
                    Dispose(true);
                    throw new ImportFileException("The workbook has no worksheet named '" + sheet + "'. Worksheets: " + string.Join(", ", sheets) + ".");
                }
            }

            for (int i = 0; i < index; i++)
            {
                _reader.NextResult();
            }

            EffectiveOptions.SheetName = sheets[index];
            object[] first = ReadNonEmptyRow(out _pendingRow);
            if (first == null)
            {
                Columns = new ImportSourceColumn[0];
                _end = true;
                return;
            }

            if (options.HasHeaderRow)
            {
                string[] names = first.Select(v => v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture)).ToArray();
                int count = names.Length;
                while (count > 0 && string.IsNullOrWhiteSpace(names[count - 1]))
                {
                    count--;
                }

                Columns = BuildColumns(names.Take(count).ToArray());
            }
            else
            {
                // Without names, every column of the worksheet's used range is a source column.
                Columns = PositionalColumns(Math.Max(first.Length, _reader.FieldCount));
                _pending = first;
            }
        }

        public override bool Read()
        {
            if (_end)
            {
                return false;
            }

            object[] row;
            int excelRow;
            if (_pending != null)
            {
                row = _pending;
                excelRow = _pendingRow;
                _pending = null;
            }
            else
            {
                row = ReadNonEmptyRow(out excelRow);
                if (row == null)
                {
                    _end = true;
                    Values = null;
                    return false;
                }
            }

            RowNumber++;
            Location = "row " + excelRow.ToString(CultureInfo.InvariantCulture);
            Problem = null;
            var values = new object[Columns.Count];
            for (int i = 0; i < values.Length && i < row.Length; i++)
            {
                values[i] = row[i];
            }

            if (row.Length > Columns.Count && row.Skip(Columns.Count).Any(v => !IsEmpty(v)))
            {
                Problem = "The row has values beyond the last named column.";
            }

            Values = values;
            return true;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_reader != null)
                {
                    _reader.Dispose();
                }

                _stream.Dispose();
            }
        }

        private object[] ReadNonEmptyRow(out int excelRow)
        {
            while (_reader.Read())
            {
                _excelRow++;
                var row = new object[_reader.FieldCount];
                bool any = false;
                for (int i = 0; i < row.Length; i++)
                {
                    object value = _reader.GetValue(i);
                    row[i] = value;
                    any |= !IsEmpty(value);
                }

                if (any)
                {
                    excelRow = _excelRow;
                    return row;
                }
            }

            excelRow = _excelRow;
            return null;
        }

        private static bool IsEmpty(object value)
        {
            return value == null || value is DBNull || (value is string text && text.Trim().Length == 0);
        }
    }
}
