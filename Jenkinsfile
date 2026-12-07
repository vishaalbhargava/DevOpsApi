pipeline {
    agent any

    options {
        timestamps()
        disableConcurrentBuilds()
    }

    environment {
        // ASP.NET Core project
        API_PROJECT = 'MasterLookup.Api.csproj'

        // Temporary build directories
        API_PUBLISH = 'C:\\JenkinsBuild\\API'

        // IIS deployment directories
        API_DEPLOY = 'C:\\inetpub\\wwwroot\\MasterLookupBackend'
		
		// Actual IIS Website Name
        IIS_SITE_NAME = 'Default'
    }

    stages {

        stage('Checkout') {
            steps {
                echo 'Checking out Git source code'
                checkout scm
            }
        }

        stage('Clean Workspace') {
            steps {
                bat 'if exist "%API_PUBLISH%" rmdir /s /q "%API_PUBLISH%"'
            }
        }

        stage('Restore .NET') {
            steps {
                bat 'dotnet restore "%API_PROJECT%"'
            }
        }

        stage('Build .NET API') {
            steps {
                bat 'dotnet build "%API_PROJECT%" -c Release --no-restore'
            }
        }

        stage('Publish .NET API') {
            steps {
                bat '''
                    dotnet publish "%API_PROJECT%" ^
                    -c Release ^
                    -o "%API_PUBLISH%" ^
                    --no-restore
                '''
            }
        }
		
		stage('Validate API Publish') {
            steps {
                bat '''
                    if not exist "%API_PUBLISH%\\MasterLookup.Api.dll" (
                        echo ERROR: Published API DLL not found!
                        exit /b 1
                    )

                    echo API publish validation successful.
                '''
            }
        }
		
		/*
        stage('Deploy API to IIS') {
            steps {
                bat '''
                    if not exist "%API_DEPLOY%" mkdir "%API_DEPLOY%"

                    echo Application offline > "%API_DEPLOY%\\app_offline.htm"

                    robocopy "%API_PUBLISH%" "%API_DEPLOY%" /E /R:2 /W:5 /XF appsettings.json appsettings.Production.json

                    if errorlevel 8 exit /b 1

                    if exist "%API_DEPLOY%\\app_offline.htm" del "%API_DEPLOY%\\app_offline.htm"
                '''
            }
        }*/
		
		stage('Deploy API to IIS') {
            steps {
                powershell '''
                    $ErrorActionPreference = "Stop"

                    Import-Module WebAdministration

                    $siteName = $env:IIS_SITE_NAME
                    $source = $env:API_PUBLISH
                    $destination = $env:API_DEPLOY

                    $wasStarted = $false

                    try {
                        # Validate IIS Website
                        $site = Get-Website -Name $siteName -ErrorAction Stop

                        if ($null -eq $site) {
                            throw "IIS Website not found: $siteName"
                        }

                        # Remember initial website state
                        $wasStarted = ($site.State -eq "Started")

                        # Stop IIS Website
                        if ($wasStarted) {
                            Write-Host "Stopping IIS Website: $siteName"

                            Stop-Website -Name $siteName

                            Write-Host "IIS Website stopped successfully."
                        }

                        # Validate published files
                        if (!(Test-Path "$source\\MasterLookup.Api.dll")) {
                            throw "Published API files not found: $source"
                        }

                        # Create deployment directory
                        if (!(Test-Path $destination)) {
                            New-Item -ItemType Directory -Path $destination -Force | Out-Null
                        }

                        # Remove stale offline marker, if present
                        $offlineFile = Join-Path $destination "app_offline.htm"

                        if (Test-Path $offlineFile) {
                            Remove-Item $offlineFile -Force
                        }

                        # Deploy API files
                        Write-Host "Publishing API files to IIS..."

                        #& robocopy "$source" "$destination" /E /R:2 /W:5 /XF appsettings.json appsettings.Production.json

						& robocopy "$source" "$destination" /E /COPY:DAT /R:2 /W:5 

                        <# this is multiline comments
							/E	Copies all subdirectories, including empty ones
							/COPY:DAT	Copies data, attributes and timestamps
							/R:2	Retries failed copies twice
							/W:5	Waits 5 seconds between retries
						#>
						
						$copyResult = $LASTEXITCODE

                        if ($copyResult -ge 8) {
                            throw "API deployment failed. Robocopy exit code: $copyResult"
                        }
                        Write-Host "API deployment completed successfully."
                    }
                    finally {
                        # Restart IIS Website
                        if ($wasStarted) {
                            Write-Host "Starting IIS Website: $siteName"

                            $currentSite = Get-Website -Name $siteName -ErrorAction Stop

                            if ($currentSite.State -ne "Started") {
                                Start-Website -Name $siteName
                            }

                            Write-Host "IIS Website started successfully."
                        }
                        else {
                            Write-Host "Website was initially stopped. Keeping it stopped."
                        }
                    }
                '''
            }
        }
    }

    post {
        success {
            echo 'SUCCESS: API deployed successfully!'
        }

        failure {
            echo 'FAILED: Please check Jenkins console output.'
        }

        always {
            echo 'Jenkins pipeline execution completed.'
        }
    }
}