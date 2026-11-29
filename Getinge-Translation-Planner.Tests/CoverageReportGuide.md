How to generate a coverage report.
1. Install the report generation tool:
    dotnet tool install -g dotnet-reportgenerator-globaltool

1. Run the command to execute and save data for each test:
    dotnet test --collect:"XPlat Code Coverage"

2. Run the command to generate the report:
    reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"CoverageReport" -reporttypes:Html

If any errors occur try running: 'dotnet clean' then 'dotnet restore'


Your Coverage report should now appear in the CoverageReport Folder, open index.html for an overview or a speecific files report like Getinge_Translation_Planner_EmailService.html for directly checkin a file.

NOTE: the CoverageReport folder will appear in the directory you run the reportgenerator command in and not a specific dir.