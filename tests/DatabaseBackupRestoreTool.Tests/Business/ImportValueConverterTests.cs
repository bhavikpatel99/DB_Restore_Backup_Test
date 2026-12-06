using System;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Models;
using DatabaseBackupRestoreTool.Data.Import;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class ImportValueConverterTests
    {
        private static ImportValueConverter Converter(string culture = "", string dateFormat = null, bool emptyTextIsNull = true, bool trim = true)
        {
            return new ImportValueConverter(new ImportFileOptions { CultureName = culture, DateFormat = dateFormat, EmptyTextIsNull = emptyTextIsNull, TrimValues = trim });
        }

        private static TableColumnInfo Column(string type, int maxLength = 0, int precision = 0, int scale = 0)
        {
            return new TableColumnInfo { Name = "C", TypeName = type, MaxLength = maxLength, Precision = precision, Scale = scale, IsNullable = true };
        }

        [Test]
        public void Null_and_empty_text_are_empty()
        {
            Assert.That(Converter().Convert(null, Column("int")).Kind, Is.EqualTo(ImportValueKind.Empty));
            Assert.That(Converter().Convert(DBNull.Value, Column("int")).Kind, Is.EqualTo(ImportValueKind.Empty));
            Assert.That(Converter().Convert("   ", Column("int")).Kind, Is.EqualTo(ImportValueKind.Empty));
            Assert.That(Converter().Convert("", Column("nvarchar", 10)).Kind, Is.EqualTo(ImportValueKind.Empty));
        }

        [Test]
        public void Empty_text_stays_text_when_configured()
        {
            ImportValueResult result = Converter(emptyTextIsNull: false).Convert("", Column("nvarchar", 10));
            Assert.That(result.Kind, Is.EqualTo(ImportValueKind.Value));
            Assert.That(result.Value, Is.EqualTo(string.Empty));
        }

        [Test]
        public void Text_is_trimmed_and_length_checked()
        {
            Assert.That(Converter().Convert("  abc ", Column("varchar", 3)).Value, Is.EqualTo("abc"));
            Assert.That(Converter(trim: false).Convert(" ab", Column("varchar", 3)).Value, Is.EqualTo(" ab"));
            ImportValueResult tooLong = Converter().Convert("abcd", Column("nvarchar", 3));
            Assert.That(tooLong.Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(tooLong.Error, Does.Contain("4 characters").And.Contain("at most 3"));
            Assert.That(Converter().Convert(new string('x', 5000), Column("nvarchar", -1)).Kind, Is.EqualTo(ImportValueKind.Value));
        }

        [Test]
        public void Numbers_and_dates_become_text_for_text_columns()
        {
            Assert.That(Converter().Convert(12.5d, Column("nvarchar", 20)).Value, Is.EqualTo("12.5"));
            Assert.That(Converter().Convert(new DateTime(2024, 3, 1), Column("nvarchar", 20)).Value, Is.EqualTo("2024-03-01"));
            Assert.That(Converter().Convert(true, Column("nvarchar", 20)).Value, Is.EqualTo("true"));
            Assert.That(Converter().Convert(new byte[] { 1, 0xAB }, Column("varchar", 20)).Value, Is.EqualTo("0x01AB"));
        }

        [TestCase("int", "42", 42)]
        [TestCase("int", "-7", -7)]
        [TestCase("int", "1e3", 1000)]
        [TestCase("int", "1,234", 1234)]
        public void Integers_are_parsed(string type, string text, int expected)
        {
            ImportValueResult result = Converter().Convert(text, Column(type));
            Assert.That(result.Kind, Is.EqualTo(ImportValueKind.Value), result.Error);
            Assert.That(result.Value, Is.EqualTo(expected));
            Assert.That(result.Value, Is.TypeOf<int>());
        }

        [Test]
        public void Integer_types_get_their_clr_type_and_range()
        {
            Assert.That(Converter().Convert(5L, Column("bigint")).Value, Is.TypeOf<long>());
            Assert.That(Converter().Convert(5d, Column("smallint")).Value, Is.TypeOf<short>());
            Assert.That(Converter().Convert("255", Column("tinyint")).Value, Is.EqualTo((byte)255));
            Assert.That(Converter().Convert("256", Column("tinyint")).Error, Does.Contain("outside the range of tinyint"));
            Assert.That(Converter().Convert("2147483648", Column("int")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter().Convert(1.5d, Column("int")).Error, Does.Contain("not a whole number"));
            Assert.That(Converter().Convert("abc", Column("int")).Error, Does.Contain("not a whole number"));
        }

        [Test]
        public void Thousands_separators_only_where_they_belong()
        {
            // "1.5" in a culture that groups with dots must not become 15.
            Assert.That(Converter("de-DE").Convert("1.5", Column("int")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter("de-DE").Convert("1.234", Column("int")).Value, Is.EqualTo(1234));
            Assert.That(Converter("de-DE").Convert("1.234,56", Column("decimal", 0, 10, 2)).Value, Is.EqualTo(1234.56m));
            Assert.That(Converter().Convert("1,5", Column("decimal", 0, 10, 2)).Kind, Is.EqualTo(ImportValueKind.Error));
        }

        [TestCase("1", true)]
        [TestCase("0", false)]
        [TestCase("TRUE", true)]
        [TestCase("no", false)]
        [TestCase("Y", true)]
        public void Bits_accept_common_spellings(string text, bool expected)
        {
            Assert.That(Converter().Convert(text, Column("bit")).Value, Is.EqualTo(expected));
        }

        [Test]
        public void Bits_reject_other_values()
        {
            Assert.That(Converter().Convert("2", Column("bit")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter().Convert("maybe", Column("bit")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter().Convert(1d, Column("bit")).Value, Is.EqualTo(true));
            Assert.That(Converter().Convert(true, Column("bit")).Value, Is.EqualTo(true));
        }

        [Test]
        public void Decimals_round_to_the_scale_with_a_warning_and_check_precision()
        {
            ImportValueResult rounded = Converter().Convert("12.345", Column("decimal", 0, 5, 2));
            Assert.That(rounded.Value, Is.EqualTo(12.35m));
            Assert.That(rounded.Warning, Does.Contain("Rounded to 2"));
            Assert.That(Converter().Convert("123.4", Column("decimal", 0, 5, 2)).Value, Is.EqualTo(123.4m));
            Assert.That(Converter().Convert("1234.5", Column("decimal", 0, 5, 2)).Error, Does.Contain("too many digits"));
            Assert.That(Converter().Convert(0.1d, Column("numeric", 0, 5, 2)).Value, Is.EqualTo(0.1m));
            Assert.That(Converter().Convert("2.5E2", Column("decimal", 0, 10, 2)).Value, Is.EqualTo(250m));
        }

        [Test]
        public void Money_ranges_are_checked()
        {
            Assert.That(Converter().Convert("214748.3647", Column("smallmoney")).Value, Is.EqualTo(214748.3647m));
            Assert.That(Converter().Convert("214748.3648", Column("smallmoney")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter().Convert("922337203685477.5807", Column("money")).Kind, Is.EqualTo(ImportValueKind.Value));
        }

        [Test]
        public void Floats_and_reals()
        {
            Assert.That(Converter().Convert("1.5", Column("float")).Value, Is.EqualTo(1.5d));
            Assert.That(Converter().Convert("1.5", Column("real")).Value, Is.EqualTo(1.5f));
            Assert.That(Converter().Convert("1e300", Column("real")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter().Convert(double.NaN, Column("float")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter().Convert(3L, Column("float")).Value, Is.EqualTo(3d));
        }

        [Test]
        public void Iso_dates_are_always_accepted()
        {
            Assert.That(Converter("de-DE").Convert("2024-12-31", Column("date")).Value, Is.EqualTo(new DateTime(2024, 12, 31)));
            Assert.That(Converter().Convert("2024-12-31T13:45:10.123", Column("datetime2")).Value, Is.EqualTo(new DateTime(2024, 12, 31, 13, 45, 10, 123)));
            Assert.That(Converter().Convert("20241231", Column("datetime")).Value, Is.EqualTo(new DateTime(2024, 12, 31)));
        }

        [Test]
        public void Culture_and_exact_formats()
        {
            Assert.That(Converter("de-DE").Convert("31.12.2024", Column("date")).Value, Is.EqualTo(new DateTime(2024, 12, 31)));
            Assert.That(Converter("en-US").Convert("12/31/2024", Column("date")).Value, Is.EqualTo(new DateTime(2024, 12, 31)));
            Assert.That(Converter(dateFormat: "dd/MM/yyyy").Convert("31/12/2024", Column("date")).Value, Is.EqualTo(new DateTime(2024, 12, 31)));
            Assert.That(Converter(dateFormat: "dd/MM/yyyy").Convert("12/31/2024", Column("date")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter().Convert("not a date", Column("date")).Error, Does.Contain("is not a date"));
        }

        [Test]
        public void Date_ranges_and_adjustments()
        {
            Assert.That(Converter().Convert("1700-01-01", Column("datetime")).Error, Does.Contain("1753"));
            Assert.That(Converter().Convert("1700-01-01", Column("datetime2", 0, 0, 7)).Kind, Is.EqualTo(ImportValueKind.Value));
            Assert.That(Converter().Convert("2080-01-01", Column("smalldatetime")).Kind, Is.EqualTo(ImportValueKind.Error));
            ImportValueResult dateOnly = Converter().Convert("2024-01-02 10:30:00", Column("date"));
            Assert.That(dateOnly.Value, Is.EqualTo(new DateTime(2024, 1, 2)));
            Assert.That(dateOnly.Warning, Does.Contain("time of day is dropped"));
        }

        [Test]
        public void Offsets_are_dropped_with_a_warning_for_columns_without_time_zone()
        {
            ImportValueResult result = Converter().Convert("2024-05-01T13:45:00+02:00", Column("datetime2", 0, 0, 7));
            Assert.That(result.Value, Is.EqualTo(new DateTime(2024, 5, 1, 13, 45, 0)));
            Assert.That(result.Warning, Does.Contain("offset is ignored"));
        }

        [Test]
        public void Datetimeoffset_keeps_or_assumes_the_offset()
        {
            ImportValueResult with = Converter().Convert("2024-05-01T13:45:00+02:00", Column("datetimeoffset", 0, 0, 7));
            Assert.That(with.Value, Is.EqualTo(new DateTimeOffset(2024, 5, 1, 13, 45, 0, TimeSpan.FromHours(2))));
            ImportValueResult without = Converter().Convert("2024-05-01 13:45", Column("datetimeoffset", 0, 0, 7));
            Assert.That(((DateTimeOffset)without.Value).Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(without.Warning, Does.Contain("+00:00"));
        }

        [Test]
        public void Excel_values_for_dates_and_times()
        {
            ImportValueResult serial = Converter().Convert(45292d, Column("date"));
            Assert.That(serial.Value, Is.EqualTo(new DateTime(2024, 1, 1)));
            Assert.That(serial.Warning, Does.Contain("serial number"));
            Assert.That(Converter().Convert(0.5d, Column("time", 0, 0, 7)).Value, Is.EqualTo(TimeSpan.FromHours(12)));
            Assert.That(Converter().Convert(new DateTime(1899, 12, 30, 8, 15, 0), Column("time", 0, 0, 7)).Value, Is.EqualTo(new TimeSpan(8, 15, 0)));
        }

        [Test]
        public void Times()
        {
            Assert.That(Converter().Convert("08:30", Column("time", 0, 0, 7)).Value, Is.EqualTo(new TimeSpan(8, 30, 0)));
            Assert.That(Converter().Convert("23:59:59.5", Column("time", 0, 0, 7)).Value, Is.EqualTo(new TimeSpan(0, 23, 59, 59, 500)));
            Assert.That(Converter().Convert("25:00", Column("time", 0, 0, 7)).Kind, Is.EqualTo(ImportValueKind.Error));
        }

        [Test]
        public void Guids_and_binary()
        {
            var id = Guid.NewGuid();
            Assert.That(Converter().Convert(id.ToString(), Column("uniqueidentifier")).Value, Is.EqualTo(id));
            Assert.That(Converter().Convert("nope", Column("uniqueidentifier")).Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(Converter().Convert("0x0A0B", Column("varbinary", 10)).Value, Is.EqualTo(new byte[] { 10, 11 }));
            Assert.That(Converter().Convert("AQI=", Column("varbinary", 10)).Value, Is.EqualTo(new byte[] { 1, 2 }));
            Assert.That(Converter().Convert("0x010203", Column("binary", 2)).Error, Does.Contain("3 bytes"));
            Assert.That(Converter().Convert("not base64!", Column("varbinary", -1)).Kind, Is.EqualTo(ImportValueKind.Error));
        }

        [Test]
        public void Xml_must_be_well_formed_and_never_resolves_dtds()
        {
            Assert.That(Converter().Convert("<a><b/></a>", Column("xml", -1)).Kind, Is.EqualTo(ImportValueKind.Value));
            Assert.That(Converter().Convert("<a>", Column("xml", -1)).Error, Does.Contain("not well-formed XML"));
            Assert.That(Converter().Convert("<!DOCTYPE a [<!ENTITY x SYSTEM \"file:///etc/passwd\">]><a>&x;</a>", Column("xml", -1)).Kind, Is.EqualTo(ImportValueKind.Error));
        }

        [Test]
        public void Sql_default_and_expressions()
        {
            Assert.That(Converter().Convert(ImportSpecialValue.Default, Column("int")).Kind, Is.EqualTo(ImportValueKind.Default));
            ImportValueResult expression = Converter().Convert(ImportSpecialValue.Unsupported("GETDATE()"), Column("datetime"));
            Assert.That(expression.Kind, Is.EqualTo(ImportValueKind.Error));
            Assert.That(expression.Error, Does.Contain("SQL expression").And.Contain("literal").And.Not.Contain("GETDATE"), "messages never quote the value");
        }

        [Test]
        public void Unknown_culture_is_reported()
        {
            Assert.Throws<ArgumentException>(() => ImportValueConverter.ResolveCulture("xx-NOPE-zz"));
        }

        [Test]
        public void Display_shortens_values()
        {
            Assert.That(ImportValueConverter.Display(new string('a', 200)).Length, Is.LessThanOrEqualTo(83));
            Assert.That(ImportValueConverter.Display(null), Is.Null);
            Assert.That(ImportValueConverter.Display("a\r\nb"), Is.EqualTo("a  b"));
        }
    }
}
