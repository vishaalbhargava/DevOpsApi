pipeline {
    agent any

    options {
        timestamps()
        disableConcurrentBuilds()
    }

    environment {
        // ASP.NET Core project
        API_PROJECT = 'D:\DotNetProjects\Live Projects\GIT Sandbox\DevOpsProject\MasterLookup.Api\MasterLookup.Api.csproj'

        // Temporary build directories
        API_PUBLISH = 'C:\\JenkinsBuild\\API'

        // IIS deployment directories
        API_DEPLOY = 'C:\\inetpub\\wwwroot\\MasterLookupBackend'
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