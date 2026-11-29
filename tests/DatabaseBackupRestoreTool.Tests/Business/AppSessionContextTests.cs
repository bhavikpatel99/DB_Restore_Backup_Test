using DatabaseBackupRestoreTool.Business.Models;
using DatabaseBackupRestoreTool.Business.Services;
using NUnit.Framework;

namespace DatabaseBackupRestoreTool.Tests.Business
{
    [TestFixture]
    public class AppSessionContextTests
    {
        [Test]
        public void Update_applies_changes_and_raises_Changed()
        {
            var context = new AppSessionContext();
            int raised = 0;
            context.Changed += (s, e) => raised++;

            context.Update(s => { s.IsConnected = true; s.DatabaseName = "RecruitmentDB"; });

            Assert.That(raised, Is.EqualTo(1));
            Assert.That(context.GetSnapshot().DatabaseName, Is.EqualTo("RecruitmentDB"));
        }

        [Test]
        public void Snapshots_are_copies()
        {
            var context = new AppSessionContext();
            SessionState snapshot = context.GetSnapshot();

            snapshot.IsConnected = true;

            Assert.That(context.GetSnapshot().IsConnected, Is.False);
        }

        [Test]
        public void A_failing_mutation_leaves_the_state_unchanged()
        {
            var context = new AppSessionContext();

            Assert.Throws<System.InvalidOperationException>(() => context.Update(s =>
            {
                s.DatabaseName = "Half-applied";
                throw new System.InvalidOperationException();
            }));

            Assert.That(context.GetSnapshot().DatabaseName, Is.Null);
        }
    }
}
