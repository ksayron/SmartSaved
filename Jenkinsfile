pipeline {
    agent any

    options {
        timestamps()
    }

    stages {
        stage('Restore') {
            steps {
                sh 'dotnet --info'
                sh 'dotnet restore PersonalKnowledgeBot.sln'
            }
        }

        stage('Build') {
            steps {
                sh 'dotnet build PersonalKnowledgeBot.sln --configuration Release --no-restore'
            }
        }

        stage('Test') {
            steps {
                sh 'mkdir -p TestResults'
                sh 'dotnet test PersonalKnowledgeBot.sln --configuration Release --no-build --logger \"trx;LogFileName=test_results.trx\" --results-directory ./TestResults'
            }
            post {
                always {
                    archiveArtifacts artifacts: 'TestResults/**/*.trx', allowEmptyArchive: true
                }
            }
        }
    }
}
