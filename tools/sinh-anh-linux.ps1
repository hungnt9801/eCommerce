# sinh-anh-linux.ps1 - dieu khien sinh bo anh chuan so anh Playwright TREN LINUX cho WP-52 (U52-2, D-405 (a)).
#
# Muc dich: dung image dan xuat (tools/sinh-anh-linux/Dockerfile), chay tren may dev co Docker Desktop
# (Linux engine) de tai sinh dung tai cho bo anh chuan trong apps/admin-web/e2e/visual/__screenshots__/.
#
# Vi sao COPY ma nguon (khong bind-mount): filesystem Windows lam pnpm symlink/EPERM khi cai dat va chay
# Playwright; vi vay `git archive HEAD` -> src.tar -> `docker cp` vao filesystem Linux cua container.
#
# Vi sao DB sach `ecommerce_u52`: migrate/seed tren DB rieng de khong cham DB dev; `e2e/support/psql.ts`
# goi `docker exec ecommerce-postgres` nen container phai mount /var/run/docker.sock.
#
# CANH BAO:
#   - KHONG noi `maxDiffPixelRatio`, KHONG bo ca, KHONG `continue-on-error` de xanh.
#   - Chi chay tren Linux engine; anh chuan Windows KHONG dung de so tren CI Linux.
#   - Script chay duoc tu tools/ ma khong can tham so -Repo.
#
# Vi du:
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo Dung
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo ChuanBi
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo Chay -Phase prepare
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo TrangThai -Phase prepare
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo Chay -Phase sinh
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo Chay -Phase kiem-route
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo Chay -Phase kiem-story
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo CopyRa
#   pwsh -File tools/sinh-anh-linux.ps1 -CheDo Don
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet('Dung', 'ChuanBi', 'Chay', 'TrangThai', 'CopyRa', 'Don')]
    [string]$CheDo,

    [ValidateSet('env', 'prepare', 'sinh', 'kiem-route', 'kiem-story', 'list')]
    [string]$Phase,

    [string]$Image = 'ecommerce-sinh-anh-linux:u52',
    [string]$Container = 'u52-sinh-anh',
    [string]$Database = 'ecommerce_u52',
    [string]$PgContainer = 'ecommerce-postgres',
    [string]$PgUser = 'ecommerce',
    [string]$PgPassword = 'ecommerce_dev_only',
    [int]$PgPort = 5433,
    [int]$RedisPort = 6380
)

$ErrorActionPreference = 'Stop'

# Script nam trong tools/ => Repo la thu muc cha cua tools/.
$Repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$ThuMuc = Join-Path $Repo 'artifacts/agents/sinh-anh-linux'
$Dockerfile = Join-Path $PSScriptRoot 'sinh-anh-linux/Dockerfile'
$RunSh = Join-Path $ThuMuc 'run.sh'
New-Item -ItemType Directory -Force $ThuMuc | Out-Null

# Noi dung bash chay TRONG container. Tu chua (khong phu thuoc tep run.sh rieng trong repo);
# ghi ra $ThuMuc/run.sh o -CheDo ChuanBi roi `docker cp` vao container.
$RunShNoiDung = @'
#!/usr/bin/env bash
# Sinh anh chuan so anh tren Linux - WP-52 / U52-2 (D-405 (a)).
# Chay TRONG container dan xuat (xem Dockerfile). Moi phase mot lenh de ORCH chay nen + poll.
set -euo pipefail
cd /work
mkdir -p /work/.logs

export CI=true
export DOTNET_NOLOGO=1
export DOTNET_CLI_TELEMETRY_OPTOUT=1
export NEXT_TELEMETRY_DISABLED=1
export E2E_PG_CONTAINER="${E2E_PG_CONTAINER:-ecommerce-postgres}"
export E2E_PG_DATABASE="${E2E_PG_DATABASE:-ecommerce_u52}"
export E2E_PG_USER="${E2E_PG_USER:-ecommerce}"
export E2E_API="${E2E_API:-http://localhost:54275}"
export E2E_WEB="${E2E_WEB:-http://localhost:3000}"
export E2E_BUSINESS="${E2E_BUSINESS:-230222}"

PW="pnpm --filter @ecommerce/admin-web exec playwright test"

case "${1:-}" in
  env)
    echo "node=$(node -v)"
    echo "pnpm=$(pnpm -v)"
    echo "dotnet=$(dotnet --version)"
    echo "playwright=$(pnpm --filter @ecommerce/admin-web exec playwright --version)"
    echo "fc-match-Inter=$(fc-match Inter)"
    echo "fc-match-sans=$(fc-match sans-serif)"
    echo "uname=$(uname -srm)"
    grep -E '^(PRETTY_NAME|VERSION_ID)=' /etc/os-release || true
    ;;
  prepare)
    echo "== pnpm install =="
    pnpm install --frozen-lockfile
    echo "== dotnet build =="
    dotnet build eCommerce.slnx -v m
    echo "== DbMigrator (DB sach ecommerce_u52) =="
    ( cd src/eCommerce.DbMigrator && dotnet run --no-build -c Debug )
    echo "== pnpm build (Next) =="
    pnpm build
    echo "== build-storybook =="
    pnpm --filter @ecommerce/ui build-storybook
    ;;
  sinh)
    echo "== LUOT SINH (DUY NHAT --update) route =="
    $PW -c e2e/visual/playwright.visual.config.ts --update-snapshots
    echo "== LUOT SINH story =="
    $PW -c e2e/visual/playwright.story.config.ts --update-snapshots
    ;;
  kiem-route)
    echo "== LUOT KIEM SACH route (khong --update) =="
    $PW -c e2e/visual/playwright.visual.config.ts
    ;;
  kiem-story)
    echo "== LUOT KIEM SACH story (khong --update) =="
    $PW -c e2e/visual/playwright.story.config.ts
    ;;
  list)
    echo "== --list route =="
    $PW -c e2e/visual/playwright.visual.config.ts --list
    echo "== --list story =="
    $PW -c e2e/visual/playwright.story.config.ts --list
    ;;
  *)
    echo "phase khong hop le: ${1:-<rong>}" >&2
    exit 2
    ;;
esac
'@

function Invoke-Docker {
    param([Parameter(ValueFromRemainingArguments = $true)][string[]]$Arg)
    & docker @Arg
    if ($LASTEXITCODE -ne 0) { throw "docker $($Arg -join ' ') -> exit $LASTEXITCODE" }
}

function Get-TrangThaiContainer {
    (& docker inspect --format '{{.State.Status}}' $Container 2>$null)
}

switch ($CheDo) {
    'Dung' {
        # Invoke-Docker la advanced function (co ValueFromRemainingArguments) nen PowerShell tu them common
        # parameter; co ngan trung tien to common parameter bi nuot (vi du `-d` -> `-Debug`, `-v` -> `-Verbose`)
        # va mat khoi lenh docker. Vay trong moi lenh Invoke-Docker luon dung co dai (--tag/--file/--detach/...).
        Invoke-Docker build --tag $Image --file $Dockerfile (Split-Path $Dockerfile)
    }

    'ChuanBi' {
        # 1) image
        $co = (& docker images --format '{{.Repository}}:{{.Tag}}' | Where-Object { $_ -eq $Image })
        if (-not $co) { Invoke-Docker build --tag $Image --file $Dockerfile (Split-Path $Dockerfile) }

        # 2) DB sach rieng
        Invoke-Docker exec $PgContainer psql --username $PgUser --dbname postgres -c "DROP DATABASE IF EXISTS $Database"
        Invoke-Docker exec $PgContainer psql --username $PgUser --dbname postgres -c "CREATE DATABASE $Database"

        # 3) container moi
        & docker rm -f $Container 2>$null | Out-Null
        $envFile = Join-Path $ThuMuc 'container.env'
        @(
            "ConnectionStrings__Default=Host=host.docker.internal;Port=$PgPort;Database=$Database;Username=$PgUser;Password=$PgPassword"
            "Redis__Configuration=host.docker.internal:$RedisPort"
            "E2E_PG_CONTAINER=$PgContainer"
            "E2E_PG_DATABASE=$Database"
            "E2E_PG_USER=$PgUser"
            "E2E_API=http://localhost:54275"
            "E2E_WEB=http://localhost:3000"
            "E2E_BUSINESS=230222"
            "ASPNETCORE_ENVIRONMENT=Development"
        ) | Set-Content -Path $envFile -Encoding utf8NoBOM
        # --workdir: image dan xuat bang `docker commit` co the mat `WORKDIR /work` cua Dockerfile
        # (WorkingDir rong) => khong co /work, buoc `tar -C /work` ben duoi do. Docker tu tao thu muc nay.
        Invoke-Docker run --detach --name $Container `
            --workdir /work `
            --add-host host.docker.internal:host-gateway `
            --volume /var/run/docker.sock:/var/run/docker.sock `
            --env-file $envFile `
            $Image

        # 4) copy ma nguon (chi tep track) + run.sh
        # run.sh ghi ra dia voi LF (CRLF lam `set -euo pipefail` loi tren bash) va UTF-8 khong BOM.
        $runShLf = $RunShNoiDung -replace "`r`n", "`n"
        [System.IO.File]::WriteAllText($RunSh, $runShLf, (New-Object System.Text.UTF8Encoding($false)))

        $tar = Join-Path $ThuMuc 'src.tar'
        & git -C $Repo archive --format=tar -o $tar HEAD
        if ($LASTEXITCODE -ne 0) { throw 'git archive loi' }
        Invoke-Docker cp $tar "${Container}:/tmp/src.tar"
        Invoke-Docker exec $Container tar -xf /tmp/src.tar -C /work
        Invoke-Docker exec $Container rm --force /tmp/src.tar
        Invoke-Docker exec $Container mkdir --parents /work/.logs
        Invoke-Docker cp $RunSh "${Container}:/work/run.sh"
        Invoke-Docker exec $Container chmod +x /work/run.sh
        Write-Output "OK: chuan bi xong (image=$Image, container=$Container, db=$Database)"
    }

    'Chay' {
        if (-not $Phase) { throw 'Can -Phase (env|prepare|sinh|kiem-route|kiem-story|list)' }
        $inner = "bash /work/run.sh $Phase > /work/.logs/$Phase.log 2>&1; echo `$? > /work/.logs/$Phase.exit"
        Invoke-Docker exec --detach $Container bash -lc $inner
        Write-Output "OK: da chay phase '$Phase' (detached). Poll: -CheDo TrangThai -Phase $Phase"
    }

    'TrangThai' {
        if (-not $Phase) { throw 'Can -Phase' }
        $status = Get-TrangThaiContainer
        $exit = (& docker exec $Container cat "/work/.logs/$Phase.exit" 2>$null)
        Write-Output "container=$status phase=$Phase exit=$exit"
        if (Test-Path (Join-Path $ThuMuc 'container.env')) {
            Write-Output '--- 8 dong cuoi log ---'
            & docker exec $Container tail -n 8 "/work/.logs/$Phase.log"
        }
    }

    'CopyRa' {
        $dichAnh = Join-Path $Repo 'apps/admin-web/e2e/visual/__screenshots__'
        New-Item -ItemType Directory -Force $dichAnh | Out-Null
        Invoke-Docker cp "${Container}:/work/apps/admin-web/e2e/visual/__screenshots__/." $dichAnh
        $dichRun = Join-Path $ThuMuc 'run'
        New-Item -ItemType Directory -Force $dichRun | Out-Null
        foreach ($f in @('axe-summary.json', 'axe-matrix-summary.json')) {
            & docker cp "${Container}:/work/apps/admin-web/e2e/visual/.run/$f" (Join-Path $dichRun $f) 2>$null
        }
        & docker exec $Container tar -cf /tmp/logs.tar -C /work .logs 2>$null
        Invoke-Docker cp "${Container}:/tmp/logs.tar" (Join-Path $ThuMuc 'logs.tar')
        Write-Output 'OK: da copy anh + log ra host'
    }

    'Don' {
        & docker rm -f $Container 2>$null | Out-Null
        Write-Output "OK: da xoa container $Container"
    }
}
