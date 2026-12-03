$result = 0
Get-ChildItem -rec `
| Where-Object { $_.Name -eq "TestResults" } `
| ForEach-Object {
	Remove-Item  $_.FullName -Recurse
}

Get-ChildItem -rec `
| Where-Object { $_.Name -eq "SonarQube.xml" } `
| ForEach-Object {
	Remove-Item  $_.FullName
}

$sonarToken = $env:SONAR_TOKEN
$sonarEnabled = ![string]::IsNullOrWhiteSpace($sonarToken)
if ($sonarEnabled) {
	$sonarArgs = @(
		"begin",
		"/k:aguacongas_TheIdServer",
		"/o:aguacongas",
		"/d:sonar.host.url=https://sonarcloud.io",
		"/d:sonar.token=$sonarToken",
		"/d:sonar.qualitygate.wait=true",
		"/d:sonar.exclusions=**/*.ps1,**/*.psm1,**/*.psd1",
		"/d:sonar.coverageReportPaths=coverage\SonarQube.xml",
		"/v:$env:VERSION"
	)
	$prNumber = $env:SONAR_PULL_REQUEST_KEY
	if ($prNumber) {
		$prBranch = $env:SONAR_PULL_REQUEST_BRANCH
		$prBase = $env:SONAR_PULL_REQUEST_BASE
		$sonarArgs += "/d:sonar.pullrequest.key=$prNumber"
		if ($prBranch) { $sonarArgs += "/d:sonar.pullrequest.branch=$prBranch" }
		if ($prBase) { $sonarArgs += "/d:sonar.pullrequest.base=$prBase" }
	}
	else {
		$branch = $env:GITHUB_REF_NAME
		if ($branch) { $sonarArgs += "/d:sonar.branch.name=$branch" }
	}
	Write-Host "Starting SonarCloud analysis"
	dotnet sonarscanner @sonarArgs
	if ($LASTEXITCODE -ne 0) { throw "SonarCloud analysis could not start" }
}
else {
	Write-Host "SONAR_TOKEN is not configured; running tests without SonarCloud analysis"
}

Write-Host "dotnet test -c Release --settings coverletArgs.runsettings"

dotnet test -c Release --blame --blame-hang-timeout 5m --collect:"XPlat Code Coverage" --settings coverletArgs.runsettings -v q

if ($LASTEXITCODE -ne 0) {
	$result = $LASTEXITCODE
}

if ($sonarEnabled) {
	$merge = ""
	Get-ChildItem -Recurse `
	| Where-Object { $_.Name -eq "coverage.cobertura.xml" } `
	| ForEach-Object {
		$merge = "$($_.FullName);$merge"
	}
	if ($merge) {
		Write-Host $merge
		reportgenerator "-reports:$merge" "-targetdir:coverage" "-reporttypes:SonarQube"
		if ($LASTEXITCODE -ne 0) { throw "Coverage report generation failed" }
	}
	dotnet sonarscanner end "/d:sonar.token=$sonarToken"
	if ($LASTEXITCODE -ne 0) {
		$result = $LASTEXITCODE
	}
}

exit $result
