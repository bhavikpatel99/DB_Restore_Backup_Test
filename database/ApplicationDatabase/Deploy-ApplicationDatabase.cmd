@echo off
rem ===========================================================================
rem  Deploys the application database with sqlcmd (Windows authentication).
rem  Usage:  Deploy-ApplicationDatabase.cmd [server]
rem          Deploy-ApplicationDatabase.cmd "(localdb)\MSSQLLocalDB"
rem          Deploy-ApplicationDatabase.cmd SQL01\INSTANCE
rem  Requires sqlcmd (installed with SSMS or the SQL Server command-line tools).
rem  Scripts run in order and stop at the first error (-b).
rem ===========================================================================
setlocal
set "SERVER=%~1"
if "%SERVER%"=="" set "SERVER=(localdb)\MSSQLLocalDB"
set "HERE=%~dp0"

echo Deploying application database to %SERVER% ...
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%000_CreateDatabase.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%001_Phase1_CoreSchema.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%002_Phase2_ConnectionProfiles.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%003_Phase3_RepositoryProfiles.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%004_Phase5_ExecutionHistory.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%005_Phase6_BackupHistory.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%006_Phase7_RestoreHistory.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%007_Phase8_TestRuns.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%008_Phase9_Reporting.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%009_Phase10_Security.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%010_Phase10_DataOperations.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%011_Phase11_DataExport.sql" || goto :failed
sqlcmd -S "%SERVER%" -E -b -I -d master -i "%HERE%012_Phase12_QueryEditor.sql" || goto :failed

echo.
echo Application database deployed successfully.
exit /b 0

:failed
echo.
echo Deployment FAILED. Review the messages above.
exit /b 1
