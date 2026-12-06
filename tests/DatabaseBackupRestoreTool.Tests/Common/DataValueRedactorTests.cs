using DatabaseBackupRestoreTool.Common.Helpers;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class DataValueRedactorTests
    {
        [TestCase("Violation of PRIMARY KEY constraint 'PK_Customer'. Cannot insert duplicate key in object 'dbo.Customer'. The duplicate key value is (42, Jane (Doe)).",
                  "Violation of PRIMARY KEY constraint 'PK_Customer'. Cannot insert duplicate key in object 'dbo.Customer'. The duplicate key value is (value hidden).")]
        [TestCase("String or binary data would be truncated in table 'Db.dbo.Customer', column 'Code'. Truncated value: 'SECRET-123'.",
                  "String or binary data would be truncated in table 'Db.dbo.Customer', column 'Code'. Truncated value: (value hidden).")]
        [TestCase("Conversion failed when converting the nvarchar value 'O''Brien' to data type int.",
                  "Conversion failed when converting the nvarchar value (value hidden) to data type int.")]
        [TestCase("The given value 'abc' of type String from the data source cannot be converted to type int for Column 3 [Balance] Row 5.",
                  "The given value (value hidden) of type String from the data source cannot be converted to type int for Column 3 [Balance] Row 5.")]
        [TestCase("The INSERT statement conflicted with the FOREIGN KEY constraint \"FK_Order_Customer\".",
                  "The INSERT statement conflicted with the FOREIGN KEY constraint \"FK_Order_Customer\".")]
        public void Values_are_removed_and_names_kept(string message, string expected)
        {
            Assert.That(DataValueRedactor.Redact(message), Is.EqualTo(expected));
        }

        [Test]
        public void Null_and_empty()
        {
            Assert.That(DataValueRedactor.Redact(null), Is.Null);
            Assert.That(DataValueRedactor.Redact(string.Empty), Is.Empty);
        }
    }
}
