FROM mcr.microsoft.com/dotnet/sdk:11.0-alpine

ARG BUILD_VERSION=0.0.0

RUN apk add --no-cache jq

WORKDIR /app/

COPY src/ /app/src/
RUN dotnet publish                                                       \
    "src/LocalHub2Mqtt/LocalHub2Mqtt.csproj"                             \
    --configuration Release                                              \
    -p:DebugType=embedded                                                \
    -p:CopyDebugSymbolFilesFromPackages=false                            \
    -p:Deterministic=true -p:ContinuousIntegrationBuild=true             \
    -p:AssemblyVersion=${BUILD_VERSION} -p:FileVersion=${BUILD_VERSION}  \
    -p:Version=${BUILD_VERSION}                                          \
    -p:EnableNETAnalyzers=false                                          \
    -p:PublishSingleFile=true                                            \
    --output "/app/bin/"
RUN cp /app/bin/lh2mqtt /app/lh2mqtt
RUN rm -rf /app/src/
RUN rm -rf /app/bin/

COPY src/Docker/app/init.sh /app/init.sh
RUN chmod +x init.sh

CMD [ "/app/init.sh" ]
