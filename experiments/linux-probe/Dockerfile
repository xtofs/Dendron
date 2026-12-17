FROM mcr.microsoft.com/dotnet/sdk:10.0
RUN apt-get update && apt-get install -y --no-install-recommends xvfb xauth libwebkit2gtk-4.1-0 libgtk-3-0 dbus-x11 ca-certificates \
 && rm -rf /var/lib/apt/lists/* && cat /etc/os-release | head -2
