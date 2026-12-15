# syntax=docker/dockerfile:1

####################################
# Showrunner watchdog job (what the Stage Manager operator schedules)
# A natively compiled pass over the cluster that leaves its findings in a ConfigMap. There is no .NET runtime in the image: the binary is
# the whole program, so it starts in milliseconds and uses a few megabytes, which is what makes a short interval cheap.
# It is compiled here, in the image build, on the architecture it will run on: a native build cannot be copied between architectures.
####################################

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG VERSION=0.0.0

# The native compiler links with clang and needs the zlib headers.
RUN apt-get update \
    && apt-get install -y --no-install-recommends clang zlib1g-dev \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /src
COPY global.json Directory.Build.props Directory.Build.targets Directory.Packages.props .editorconfig .globalconfig ./
COPY Source/DotNET/Directory.Build.props Source/DotNET/
COPY Source/DotNET/Operations/ Source/DotNET/Operations/
COPY Source/DotNET/Watchdog.Report/ Source/DotNET/Watchdog.Report/
COPY Source/DotNET/WatchdogJob/ Source/DotNET/WatchdogJob/

# SourceLink reads the git repository, which is not in the image and which a binary nobody debugs has no use for.
RUN dotnet publish Source/DotNET/WatchdogJob/WatchdogJob.csproj \
    --configuration Release \
    -p:CratisProxiesSkip=true \
    -p:EnableSourceLink=false \
    -p:EnableSourceControlManagerQueries=false \
    -p:PublishRepositoryUrl=false \
    -p:EmbedUntrackedSources=false \
    "-p:Version=${VERSION}" \
    -o /out \
    && rm -f /out/*.pdb /out/*.xml /out/*.dbg

# Distroless: the binary, the C library, OpenSSL and the certificate authorities, with no shell and no package manager to leave behind.
FROM mcr.microsoft.com/dotnet/runtime-deps:11.0-azurelinux3.0-distroless
ARG VERSION=0.0.0

LABEL org.opencontainers.image.title="Showrunner Watchdog Job" \
      org.opencontainers.image.source="https://github.com/Cratis/Showrunner" \
      org.opencontainers.image.version="${VERSION}"

WORKDIR /app
COPY --from=build /out/ ./

USER $APP_UID

ENTRYPOINT ["/app/Cratis.Showrunner.WatchdogJob"]
