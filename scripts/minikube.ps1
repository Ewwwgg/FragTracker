[CmdletBinding()]
param(
    [switch]$AcceptSqlDeveloperEula,
    [ValidatePattern('^[a-z0-9][a-z0-9._/:\-]+$')]
    [string]$DockerHubImage = ''
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$ProfileName = 'fragtracker'
$Repo = Split-Path -Parent $PSScriptRoot

function Run-Native {
    param([Parameter(Mandatory)][string]$Tool, [Parameter(Mandatory)][string[]]$NativeArgs)
    & $Tool @NativeArgs
    if ($LASTEXITCODE -ne 0) { throw "$Tool failed with exit $LASTEXITCODE." }
}

if (!$AcceptSqlDeveloperEula) {
    throw 'Read the Microsoft SQL Server Developer license, then explicitly pass -AcceptSqlDeveloperEula.'
}
foreach ($tool in @('minikube','kubectl','docker')) {
    if (!(Get-Command $tool -ErrorAction SilentlyContinue)) { throw "$tool is not installed." }
}
Push-Location $Repo
try {
    Run-Native -Tool minikube -NativeArgs @('start','-p',$ProfileName,'--driver=docker','--cpus=4','--memory=6144')
    Run-Native -Tool kubectl -NativeArgs @("--context=$ProfileName",'apply','-f','k8s/namespace.yaml')
    $found = & kubectl "--context=$ProfileName" -n fragtracker get secret fragtracker-secrets --ignore-not-found -o name
    if ($LASTEXITCODE -ne 0) { throw 'Unable to inspect Secret availability.' }
    if (!$found) {
        $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
        $bytes = New-Object byte[] 24
        $steamBytes = New-Object byte[] 24
        try {
            $rng.GetBytes($bytes)
            $rng.GetBytes($steamBytes)
            $dbPassword = 'F9z_' + ([Convert]::ToBase64String($bytes).TrimEnd('='))
            $steamToken = [Convert]::ToBase64String($steamBytes).TrimEnd('=')
        }
        finally { $rng.Dispose() }
        $secretObject = @{
            apiVersion = 'v1'
            kind = 'Secret'
            metadata = @{ name = 'fragtracker-secrets'; namespace = 'fragtracker' }
            type = 'Opaque'
            stringData = @{
                MSSQL_SA_PASSWORD = $dbPassword
                Steam__WebHookToken = $steamToken
                ConnectionStrings__DefaultConnection = "Server=sql-db-service.fragtracker.svc.cluster.local,1433;Database=FragTracker;User ID=sa;Password=$dbPassword;Encrypt=True;TrustServerCertificate=True"
            }
        }
        try {
            $secretObject | ConvertTo-Json -Depth 5 -Compress | & kubectl "--context=$ProfileName" create -f -
            if ($LASTEXITCODE -ne 0) { throw 'Unable to create the demo Kubernetes Secret.' }
        }
        finally { Remove-Variable dbPassword,steamToken,secretObject,bytes,steamBytes -ErrorAction SilentlyContinue }
    }
    if (!$DockerHubImage) {
        Run-Native -Tool docker -NativeArgs @('build','-t','fragtracker-app:local','.')
        Run-Native -Tool minikube -NativeArgs @('image','load','-p',$ProfileName,'--overwrite=true','fragtracker-app:local')
    }
    Run-Native -Tool kubectl -NativeArgs @("--context=$ProfileName",'apply','-f','k8s/config.yaml','-f','k8s/mssql.yaml')
    Run-Native -Tool kubectl -NativeArgs @("--context=$ProfileName",'-n','fragtracker','rollout','status','deployment/sql-db','--timeout=420s')
    if ($DockerHubImage) {
        (Get-Content k8s/app.yaml -Raw).Replace('fragtracker-app:local', $DockerHubImage) |
            & kubectl "--context=$ProfileName" apply -f -
        if ($LASTEXITCODE -ne 0) { throw 'Unable to apply the selected Docker Hub image.' }
    } else {
        Run-Native -Tool kubectl -NativeArgs @("--context=$ProfileName",'apply','-f','k8s/app.yaml')
    }
    Run-Native -Tool kubectl -NativeArgs @("--context=$ProfileName",'-n','fragtracker','rollout','restart','deployment/fragtracker-web')
    Run-Native -Tool kubectl -NativeArgs @("--context=$ProfileName",'-n','fragtracker','rollout','status','deployment/fragtracker-web','--timeout=420s')
    Run-Native -Tool kubectl -NativeArgs @("--context=$ProfileName",'-n','fragtracker','get','pods,services,pvc')
}
finally {
    Pop-Location
}
