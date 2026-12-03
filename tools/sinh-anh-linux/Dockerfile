# Image dan xuat CHI de sinh bo anh chuan so anh tren Linux cho U52-2 (D-405 (a)) — WP-52.
# KHONG phai image san pham: chi dung tren may dev/CI de chay Playwright tren Linux engine;
# khong nam trong build path cua app, khong dua vao docker-compose hay quy trinh deploy.
# Base tag KHOP CHINH XAC @playwright/test 1.64.1 trong pnpm-lock.yaml.
FROM mcr.microsoft.com/playwright:v1.64.1-noble

ENV DEBIAN_FRONTEND=noninteractive \
    DOTNET_NOLOGO=1 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    DOTNET_SKIP_FIRST_TIME_EXPERIENCE=1 \
    DOTNET_ROOT=/usr/share/dotnet \
    NEXT_TELEMETRY_DISABLED=1 \
    PLAYWRIGHT_BROWSERS_PATH=/ms-playwright

# Cong cu he thong: git, curl, unzip, jq, fontconfig (fc-match), libicu cho .NET.
RUN apt-get update \
 && apt-get install -y --no-install-recommends \
      ca-certificates curl git unzip jq fontconfig xz-utils libicu-dev \
 && rm -rf /var/lib/apt/lists/*

# .NET SDK dung version trong global.json (10.0.400).
RUN curl -fsSL https://dot.net/v1/dotnet-install.sh -o /tmp/dotnet-install.sh \
 && bash /tmp/dotnet-install.sh --version 10.0.400 --install-dir /usr/share/dotnet \
 && ln -sf /usr/share/dotnet/dotnet /usr/local/bin/dotnet \
 && rm -f /tmp/dotnet-install.sh

# Node 24 (khop ci.yml) — tar vao /usr/local de thang node cua base image.
RUN curl -fsSL https://nodejs.org/dist/v24.16.0/node-v24.16.0-linux-x64.tar.xz -o /tmp/node.tar.xz \
 && tar -xJf /tmp/node.tar.xz -C /usr/local --strip-components=1 \
 && rm -f /tmp/node.tar.xz

# pnpm 10.22.0 (khop ci.yml:133).
RUN corepack enable && corepack prepare pnpm@10.22.0 --activate

# Docker CLI tinh (de psql.ts goi `docker exec ecommerce-postgres` qua socket mount).
RUN curl -fsSL https://download.docker.com/linux/static/stable/x86_64/docker-27.5.1.tgz -o /tmp/docker.tgz \
 && tar -xzf /tmp/docker.tgz -C /tmp \
 && mv /tmp/docker/docker /usr/local/bin/docker \
 && rm -rf /tmp/docker /tmp/docker.tgz

WORKDIR /work
CMD ["sleep", "infinity"]
