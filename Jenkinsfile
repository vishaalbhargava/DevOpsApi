pipeline {
    agent any

    options {
        timestamps()
        disableConcurrentBuilds()
    }

    environment {
        API_PROJECT = 'MasterLookup.Api.csproj'
 		CONFIGURATION       = 'Release'
        API_PUBLISH = 'D:\\JenkinsBuild\\MasterLookup_API'
        API_DEPLOY = 'D:\\JenkinsDeploy\\MasterLookup_UI\\MasterLookupBackend'
        IIS_SITE_NAME = 'Default'
		IIS_APP_POOL        = 'Classic .NET AppPool'
		GIT_BRANCH          = '*/main'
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
		
		stage('Deploy API to IIS') {
            steps {
                powershell '''
                    $ErrorActionPreference = "Stop"

                    Import-Module WebAdministration
					
					$pool = $env:IIS_APP_POOL
                    $siteName = $env:IIS_SITE_NAME
                    $source = $env:API_PUBLISH
                    $destination = $env:API_DEPLOY

                    $wasStarted     = $false
                    $poolWasStopped = $false
					
					if (!(Test-Path $source)) {
                        throw "Publish folder not found: $source"
                    }
                    
					# ---------- Pre-checks (outside try, so finally does not run) ----------
                    if (!(Test-Path "IIS:\\AppPools\\$pool")) {
                        throw "IIS App Pool not found: $pool"
                    }
					
					$site = Get-Website | Where-Object { $_.Name -eq $siteName }
                    if ($null -eq $site) {
                        throw "IIS Website not found: $siteName"
                    }
					
                    try {
						# ---------- Stop App Pool ----------
                        $state = (Get-WebAppPoolState -Name $pool).Value
                        Write-Host "Current state of app pool '$pool': $state"

                        if ($state -ne "Stopped") {
                            if ($state -ne "Stopping") {
                                Write-Host "Stopping app pool: $pool"
                                Stop-WebAppPool -Name $pool
                            }

                            # Wait up to 30 seconds for IIS to release files
                            for ($i = 0; $i -lt 30; $i++) {
                                Start-Sleep -Seconds 1
                                if ((Get-WebAppPoolState -Name $pool).Value -eq "Stopped") { break }
                            }

                            if ((Get-WebAppPoolState -Name $pool).Value -ne "Stopped") {
                                throw "App pool '$pool' did not stop within 30 seconds."
                            }
                        }
                        $poolWasStopped = $true
                        Write-Host "App pool '$pool' is stopped."

                        # ---------- Stop IIS Website ----------
                        $wasStarted = ($site.State -eq "Started")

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
						
						# ---------- Start App Pool ----------
                        if ($poolWasStopped -and (Get-WebAppPoolState -Name $pool).Value -ne "Started") {
                            Write-Host "Starting app pool: $pool"
                            Start-WebAppPool -Name $pool
                            Write-Host "App pool '$pool' started."
                        }

                        # ---------- Restart IIS Website ----------
                        if ($wasStarted) {
                            Write-Host "Starting IIS Website: $siteName"

                            $currentSite = Get-Website | Where-Object { $_.Name -eq $siteName }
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

            // Delete the Jenkins workspace (needs the "Workspace Cleanup" plugin)
            echo 'Cleaning up Jenkins workspace...'
            cleanWs(deleteDirs: true, disableDeferredWipeout: true, notFailBuild: true)

            // Optional: also remove the publish output folder (it is outside the workspace)
            bat 'if exist "%API_PUBLISH%" rmdir /s /q "%API_PUBLISH%"'
        }

        failure {
            echo 'FAILED: Please check Jenkins console output.'
        }

        always {
            echo 'Jenkins pipeline execution completed.'
        }
    }
}