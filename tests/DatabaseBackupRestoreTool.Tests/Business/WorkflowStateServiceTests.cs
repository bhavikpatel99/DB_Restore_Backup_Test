using System.Collections.Generic;
using System.Linq;
using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using DatabaseBackupRestoreTool.Common.Models;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class WorkflowStateServiceTests
    {
        private readonly WorkflowStateService _service = new WorkflowStateService();

        [Test]
        public void New_session_has_twelve_steps_with_step_one_current()
        {
            IReadOnlyList<WorkflowStepStatus> steps = _service.Evaluate(new SessionState());

            Assert.That(steps.Select(s => s.Number), Is.EqualTo(Enumerable.Range(1, 12)));
            Assert.That(Step(steps, WorkflowStepId.EnterConnectionDetails).State, Is.EqualTo(WorkflowStepState.Available));
            Assert.That(Step(steps, WorkflowStepId.EnterConnectionDetails).IsCurrent, Is.True);
            Assert.That(Step(steps, WorkflowStepId.TestConnection).State, Is.EqualTo(WorkflowStepState.Locked));
            Assert.That(Step(steps, WorkflowStepId.ExecuteScripts).State, Is.EqualTo(WorkflowStepState.Locked));
            Assert.That(Step(steps, WorkflowStepId.ViewReport).State, Is.EqualTo(WorkflowStepState.Locked));
            Assert.That(steps.Count(s => s.IsCurrent), Is.EqualTo(1));
        }

        [Test]
        public void Failed_connection_test_is_reported_and_blocks_the_next_step()
        {
            var state = new SessionState { HasConnectionDetails = true, ConnectionTestOutcome = OperationOutcome.Failed };

            IReadOnlyList<WorkflowStepStatus> steps = _service.Evaluate(state);

            Assert.That(Step(steps, WorkflowStepId.TestConnection).State, Is.EqualTo(WorkflowStepState.Failed));
            Assert.That(Step(steps, WorkflowStepId.TestConnection).IsCurrent, Is.True);
            Assert.That(Step(steps, WorkflowStepId.EstablishConnection).State, Is.EqualTo(WorkflowStepState.Locked));
        }

        [Test]
        public void Being_connected_completes_the_first_three_steps_and_unlocks_backup()
        {
            var state = new SessionState { IsConnected = true, ServerName = "SQL01", DatabaseName = "RecruitmentDB" };

            IReadOnlyList<WorkflowStepStatus> steps = _service.Evaluate(state);

            Assert.That(steps.Take(3).All(s => s.State == WorkflowStepState.Completed), Is.True);
            Assert.That(Step(steps, WorkflowStepId.EstablishConnection).Hint, Is.EqualTo("Connected to SQL01 / RecruitmentDB"));
            Assert.That(Step(steps, WorkflowStepId.TakeBackup).State, Is.EqualTo(WorkflowStepState.Available));
            Assert.That(Step(steps, WorkflowStepId.SelectRepository).IsCurrent, Is.True);
        }

        [Test]
        public void Execution_requires_connection_and_selected_scripts_but_not_a_backup()
        {
            var state = new SessionState
            {
                IsConnected = true,
                RepositoryFullName = "org/db-scripts",
                BranchName = "main",
                ScriptFolderPath = "sql",
                DownloadedScriptCount = 5,
                SelectedScriptCount = 3
            };

            IReadOnlyList<WorkflowStepStatus> steps = _service.Evaluate(state);

            Assert.That(Step(steps, WorkflowStepId.TakeBackup).IsOptional, Is.True);
            Assert.That(Step(steps, WorkflowStepId.ExecuteScripts).State, Is.EqualTo(WorkflowStepState.Available));
            Assert.That(Step(steps, WorkflowStepId.ExecuteScripts).IsCurrent, Is.True, "optional backup must not be the current step");
        }

        [TestCase(ExecutionOverallStatus.Success, WorkflowStepState.Completed)]
        [TestCase(ExecutionOverallStatus.PartialSuccess, WorkflowStepState.Failed)]
        [TestCase(ExecutionOverallStatus.Failed, WorkflowStepState.Failed)]
        [TestCase(ExecutionOverallStatus.Cancelled, WorkflowStepState.Failed)]
        public void Report_becomes_available_after_any_execution_with_results(ExecutionOverallStatus status, WorkflowStepState expectedExecutionState)
        {
            var state = new SessionState
            {
                IsConnected = true,
                RepositoryFullName = "org/db-scripts",
                BranchName = "main",
                ScriptFolderPath = "sql",
                DownloadedScriptCount = 5,
                SelectedScriptCount = 5,
                LastExecutionStatus = status
            };

            IReadOnlyList<WorkflowStepStatus> steps = _service.Evaluate(state);

            Assert.That(Step(steps, WorkflowStepId.ExecuteScripts).State, Is.EqualTo(expectedExecutionState));
            Assert.That(Step(steps, WorkflowStepId.ViewReport).State, Is.EqualTo(WorkflowStepState.Available));
        }

        [Test]
        public void NoScripts_execution_does_not_unlock_the_report()
        {
            var state = new SessionState { IsConnected = true, LastExecutionStatus = ExecutionOverallStatus.NoScripts };

            Assert.That(Step(_service.Evaluate(state), WorkflowStepId.ViewReport).State, Is.EqualTo(WorkflowStepState.Locked));
        }

        [Test]
        public void Fully_completed_workflow_has_no_current_step()
        {
            var state = new SessionState
            {
                IsConnected = true,
                RepositoryFullName = "org/db-scripts",
                BranchName = "main",
                ScriptFolderPath = "sql",
                DownloadedScriptCount = 2,
                SelectedScriptCount = 2,
                BackupOutcome = OperationOutcome.Succeeded,
                LastExecutionStatus = ExecutionOverallStatus.Success,
                LastTestRunStatus = ExecutionOverallStatus.Success,
                ReportViewed = true
            };

            IReadOnlyList<WorkflowStepStatus> steps = _service.Evaluate(state);

            Assert.That(steps.All(s => s.State == WorkflowStepState.Completed), Is.True);
            Assert.That(steps.Any(s => s.IsCurrent), Is.False);
        }

        private static WorkflowStepStatus Step(IEnumerable<WorkflowStepStatus> steps, WorkflowStepId id)
        {
            return steps.Single(s => s.StepId == id);
        }
    }
}
