using System;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Common
{
    [TestFixture]
    public class QueryMessageTests
    {
        [Test]
        public void SqlServerError_IsShownLikeSsms()
        {
            var message = new QueryMessage { Kind = QueryMessageKind.Error, Number = 208, Severity = 16, State = 1, Line = 3, Text = "Invalid object name 'dbo.X'." };

            Assert.That(message.ToString(), Is.EqualTo("Msg 208, Level 16, State 1, Line 3" + Environment.NewLine + "Invalid object name 'dbo.X'."));
        }

        [Test]
        public void ErrorWithoutNumber_IsTheToolsOwnMessage_WithoutAMsgHeader()
        {
            var plain = new QueryMessage { Kind = QueryMessageKind.Error, Text = "The query was not run:" };
            var withLine = new QueryMessage { Kind = QueryMessageKind.Error, Line = 4, Text = "Connection lost." };

            Assert.That(plain.ToString(), Is.EqualTo("The query was not run:"));
            Assert.That(withLine.ToString(), Is.EqualTo("Line 4: Connection lost."));
        }

        [Test]
        public void ProcedureError_ShowsTheProcedureLine()
        {
            var message = new QueryMessage { Kind = QueryMessageKind.Error, Number = 50000, Severity = 16, State = 1, Procedure = "dbo.usp_Check", ServerLine = 12, Line = 2, Text = "Bad input." };

            Assert.That(message.ToString(), Does.StartWith("Msg 50000, Level 16, State 1, Procedure dbo.usp_Check, Line 12"));
        }

        [Test]
        public void InformationMessage_IsTheText()
        {
            Assert.That(new QueryMessage { Kind = QueryMessageKind.Information, Text = "Done" }.ToString(), Is.EqualTo("Done"));
        }
    }
}
