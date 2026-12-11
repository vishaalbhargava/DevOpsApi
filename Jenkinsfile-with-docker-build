pipeline {
    agent any

    options {
        timestamps()
        disableConcurrentBuilds()
    }

    environment {
        // ASP.NET Core project
        API_PROJECT = 'MasterLookup.Api.csproj'

 		CONFIGURATION       = 'Release'
 
        // Temporary build directories
        API_PUBLISH = 'C:\\JenkinsBuild\\API'

        // IIS deployment directories
        API_DEPLOY = 'C:\\inetpub\\wwwroot\\MasterLookupBackend'
		
		// Actual IIS Website Name
        IIS_SITE_NAME = 'Default'
		
		IIS_APP_POOL        = 'Classic .NET AppPool'
        
		GIT_BRANCH          = '*/main'
		
		// Docker
		IMAGE_NAME = 'masterlookup-api'
        CONTAINER_NAME = 'masterlookup-container'
        DOCKER_PORT = '8080'
		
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
                bat 'dotnet build "%API_PROJECT%" -c  %CONFIGURATION% --no-restore'
            }
        }

 		stage('Test') {
            steps {
                echo 'Running tests...'
                bat 'dotnet test -c Release'
            }
        }
		
		/*
		stage('Check Docker') {
		steps {
			bat 'whoami'
			bat 'echo %PATH%'
			bat 'where docker'
			bat 'docker version'
			bat 'docker info'
			}
		}*/
		
		
		stage('Check Docker') {
			steps {
				powershell '''
					try {
						Write-Host "Checking Docker availability..."

						docker --version

						Write-Host "Building Docker Image..."

						docker build -t "${env:IMAGE_NAME}:latest" .

						if ($LASTEXITCODE -ne 0) {
							throw "Docker build failed!"
						}

						Write-Host "Docker image built successfully."
					}
					catch {
						Write-Error $_
						exit 1
					}
				'''
			}
		}

		
		stage('Docker Build') {
            steps {
                echo 'Building Docker image...'

                bat 'docker build -t %IMAGE_NAME%:latest .'
            }
        }
		
		stage('Stop Old Container') {
            steps {
                bat '''
                    docker rm -f %CONTAINER_NAME% 2>NUL
                    exit /b 0
                '''
            }
        }
		
		stage('Deploy') {
            steps {
                echo 'Starting new Docker container...'

                bat '''
                    docker run -d ^
                    --name %CONTAINER_NAME% ^
                    -p %DOCKER_PORT%:8080 ^
                    %IMAGE_NAME%:latest
                '''
            }
        }
		
        stage('Publish .NET API') {
            steps {
                bat '''
                    dotnet publish "%API_PROJECT%" ^
                    -c  %CONFIGURATION% ^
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
					
					$pool = $env:IIS_APP_POOL
                    $siteName = $env:IIS_SITE_NAME
                    $source = $env:API_PUBLISH
                    $destination = $env:API_DEPLOY

                    $wasStarted = $false
					
					if (!(Test-Path $source)) {
                        throw "Publish folder not found: $source"
                    }
                    
					if (!(Test-Path "IIS:\\AppPools\\$pool")) {
                        throw "IIS App Pool not found: $pool"
                    }
					
                    try {
						# Stop App Pool
						if ((Get-WebAppPoolState -Name $pool).Value -ne "Stopped") {
                            Stop-WebAppPool -Name $pool
                            # Wait until IIS releases files.
                            for ($i = 0; $i -lt 30; $i++) {
                                Start-Sleep -Seconds 1
                                if ((Get-WebAppPoolState -Name $pool).Value -eq "Stopped") { break }
                            }
                        }
						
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
                        
						#This PowerShell command creates the destination directory if it does not already exist.
						& New-Item -ItemType Directory -Force -Path $destination | Out-Null
						
						<# this is multiline comments
							/E	Copies all subdirectories, including empty ones
							/COPY:DAT	Copies data, attributes and timestamps
							/R:2	Retries failed copies twice
							/W:5	Waits 5 seconds between retries
						#>
						
						#& robocopy "$source" "$destination" /E /R:2 /W:5 /XF appsettings.json appsettings.Production.json
						#& robocopy "$source" "$destination" /E /COPY:DAT /R:2 /W:5 
						& robocopy $source $destination /E /COPY:DAT /DCOPY:DAT /R:3 /W:5
						
						$copyResult = $LASTEXITCODE

                        if ($copyResult -ge 8) {
                            throw "API deployment failed. Robocopy exit code: $copyResult"
                        }
						else {
							Write-Host "Files copied successfully."
							exit 0
						}
                        Write-Host "API deployment completed successfully."
                    }
                    finally {
						
						# Start App Pool
						Start-WebAppPool -Name $pool
						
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