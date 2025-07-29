# Multi-stage Dockerfile for VNC + DOSBox on Azure Container Apps
# Based on Microsoft Learn best practices for container security and optimization

# Build stage - Install and configure components
FROM ubuntu:22.04 AS builder

# Set environment variables to prevent interactive prompts
ENV DEBIAN_FRONTEND=noninteractive
ENV TZ=UTC

# Install required packages in a single layer to minimize image size
RUN apt-get update && apt-get install -y \
    # VNC Server components
    tigervnc-standalone-server \
    tigervnc-common \
    # Desktop environment (lightweight)
    xfce4 \
    xfce4-goodies \
    # DOSBox and dependencies
    dosbox \
    # Additional utilities
    curl \
    wget \
    unzip \
    supervisor \
    # X11 utilities
    x11-utils \
    x11-xserver-utils \
    # Clean up to reduce image size
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/* \
    && rm -rf /tmp/* \
    && rm -rf /var/tmp/*

# Runtime stage - Optimized final image
FROM ubuntu:22.04

# Metadata following Azure Container Apps best practices
LABEL maintainer="Azure Container Apps" \
      description="VNC Server with DOSBox for Azure Container Apps" \
      version="1.0" \
      org.opencontainers.image.title="VNC-DOSBox-ACA" \
      org.opencontainers.image.description="Lightweight VNC server with DOSBox for Azure Container Apps" \
      org.opencontainers.image.vendor="Microsoft Learn Example"

# Set environment variables
ENV DEBIAN_FRONTEND=noninteractive \
    TZ=UTC \
    VNC_PORT=5901 \
    DISPLAY=:1 \
    VNC_RESOLUTION=1024x768 \
    VNC_DEPTH=24

# Install only runtime dependencies
RUN apt-get update && apt-get install -y \
    # Core VNC and X11 runtime
    tigervnc-standalone-server \
    tigervnc-common \
    # Minimal desktop environment
    xfce4 \
    # DOSBox runtime
    dosbox \
    # Essential utilities
    net-tools \
    procps \
    # Clean up to minimize image size
    && apt-get clean \
    && rm -rf /var/lib/apt/lists/* \
    && rm -rf /tmp/* \
    && rm -rf /var/tmp/* \
    && rm -rf /var/cache/apt/archives/*

# Create non-root user following security best practices
RUN groupadd -r vncuser && \
    useradd -r -g vncuser -d /home/vncuser -s /bin/bash -c "VNC User" vncuser && \
    mkdir -p /home/vncuser/.vnc /home/vncuser/Desktop /home/vncuser/.config/xfce4 && \
    chown -R vncuser:vncuser /home/vncuser

# Switch to non-root user
USER vncuser
WORKDIR /home/vncuser

# Configure VNC server
RUN echo "vncpassword" | vncpasswd -f > /home/vncuser/.vnc/passwd && \
    chmod 600 /home/vncuser/.vnc/passwd

# Create VNC startup script with improved error handling
RUN echo '#!/bin/bash\n\
set -e\n\
\n\
# Set environment variables\n\
export DISPLAY=:1\n\
export VNC_PORT=5901\n\
export VNC_RESOLUTION=${VNC_RESOLUTION:-1024x768}\n\
export VNC_DEPTH=${VNC_DEPTH:-24}\n\
\n\
# Create xstartup script\n\
cat > ~/.vnc/xstartup << EOF\n\
#!/bin/bash\n\
unset SESSION_MANAGER\n\
unset DBUS_SESSION_BUS_ADDRESS\n\
exec startxfce4\n\
EOF\n\
chmod +x ~/.vnc/xstartup\n\
\n\
# Start VNC server with authentication\n\
echo "Starting VNC server on display $DISPLAY with resolution $VNC_RESOLUTION"\n\
vncserver :1 -geometry $VNC_RESOLUTION -depth $VNC_DEPTH -localhost no\n\
\n\
# Wait for VNC server to fully start\n\
sleep 10\n\
\n\
echo "VNC server started successfully"\n\
echo "Connect to VNC on port $VNC_PORT"\n\
echo "Resolution: $VNC_RESOLUTION, Depth: $VNC_DEPTH"\n\
echo "Password: vncpassword"\n\
\n\
# Keep container running and monitor VNC server\n\
while true; do\n\
    if ! pgrep -f "Xtigervnc.*:1" > /dev/null; then\n\
        echo "VNC server stopped, restarting..."\n\
        # Kill any remaining VNC processes for display :1\n\
        vncserver -kill :1 >/dev/null 2>&1 || true\n\
        sleep 2\n\
        # Start VNC server again\n\
        vncserver :1 -geometry $VNC_RESOLUTION -depth $VNC_DEPTH -localhost no\n\
        sleep 10\n\
    fi\n\
    sleep 30\n\
done\n\
' > /home/vncuser/start-vnc.sh && \
    chmod +x /home/vncuser/start-vnc.sh

# Create optimized DOSBox configuration
RUN echo '[sdl]\n\
fullscreen=false\n\
fulldouble=false\n\
fullresolution=original\n\
windowresolution=original\n\
output=surface\n\
autolock=true\n\
sensitivity=100\n\
waitonerror=true\n\
priority=higher,normal\n\
mapperfile=mapper-0.74-3.map\n\
usescancodes=true\n\
\n\
[dosbox]\n\
language=\n\
machine=svga_s3\n\
captures=capture\n\
memsize=16\n\
\n\
[render]\n\
frameskip=0\n\
aspect=false\n\
scaler=normal2x\n\
\n\
[cpu]\n\
core=auto\n\
cputype=auto\n\
cycles=auto\n\
cycleup=10\n\
cycledown=20\n\
\n\
[mixer]\n\
nosound=false\n\
rate=44100\n\
blocksize=1024\n\
prebuffer=25\n\
\n\
[midi]\n\
mpu401=intelligent\n\
mididevice=default\n\
midiconfig=\n\
\n\
[sblaster]\n\
sbtype=sb16\n\
sbbase=220\n\
irq=7\n\
dma=1\n\
hdma=5\n\
sbmixer=true\n\
oplmode=auto\n\
oplemu=default\n\
oplrate=44100\n\
\n\
[gus]\n\
gus=false\n\
gusrate=44100\n\
gusbase=240\n\
gusirq=5\n\
gusdma=3\n\
ultradir=C:\\ULTRASND\n\
\n\
[speaker]\n\
pcspeaker=true\n\
pcrate=44100\n\
tandy=auto\n\
tandyrate=44100\n\
disney=true\n\
\n\
[joystick]\n\
joysticktype=auto\n\
timed=true\n\
autofire=false\n\
swap34=false\n\
buttonwrap=false\n\
\n\
[serial]\n\
serial1=dummy\n\
serial2=dummy\n\
serial3=disabled\n\
serial4=disabled\n\
\n\
[dos]\n\
xms=true\n\
ems=true\n\
umb=true\n\
keyboardlayout=auto\n\
\n\
[ipx]\n\
ipx=false\n\
\n\
[autoexec]\n\
# Lines in this section will be run at startup.\n\
@echo off\n\
mount c /home/vncuser/dosbox\n\
c:\n\
echo.\n\
echo ================================================\n\
echo Welcome to DOSBox in Azure Container Apps!\n\
echo ================================================\n\
echo.\n\
echo Available commands:\n\
echo   dir         - List files\n\
echo   welcome     - Run welcome demo\n\
echo   exit        - Return to desktop\n\
echo.\n\
echo Type "welcome" to see the demo!\n\
echo.\n\
' > /home/vncuser/.dosboxrc

# Create DOS directory structure and demo content
RUN mkdir -p /home/vncuser/dosbox && \
    echo '@echo off' > /home/vncuser/dosbox/welcome.bat && \
    echo 'cls' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo ================================================' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo  Azure Container Apps - DOSBox Demo' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo ================================================' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo.' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo This DOSBox instance is running in:' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo   * A secure Linux container' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo   * With VNC remote desktop access' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo   * Deployed on Azure Container Apps' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo   * Following Microsoft Learn best practices' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo.' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo Security features:' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo   * Non-root user execution' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo   * Minimal attack surface' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo   * Optimized container layers' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo.' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'echo Type any key to continue...' >> /home/vncuser/dosbox/welcome.bat && \
    echo 'pause >nul' >> /home/vncuser/dosbox/welcome.bat && \
    chmod +x /home/vncuser/dosbox/welcome.bat

# Create a simple text file for demonstration
RUN echo 'This is a sample text file in the DOSBox C: drive.' > /home/vncuser/dosbox/readme.txt && \
    echo 'You can create, edit, and run DOS programs here.' >> /home/vncuser/dosbox/readme.txt && \
    echo 'This container demonstrates Azure Container Apps capabilities.' >> /home/vncuser/dosbox/readme.txt

# Create desktop shortcut for DOSBox
RUN echo '[Desktop Entry]\n\
Version=1.0\n\
Type=Application\n\
Name=DOSBox Demo\n\
Comment=DOSBox DOS Emulator for Azure Container Apps\n\
Exec=dosbox\n\
Icon=dosbox\n\
Path=/home/vncuser\n\
Terminal=false\n\
StartupNotify=true\n\
Categories=Game;Emulator;\n\
' > /home/vncuser/Desktop/dosbox.desktop && \
    chmod +x /home/vncuser/Desktop/dosbox.desktop

# Create desktop shortcut for terminal
RUN echo '[Desktop Entry]\n\
Version=1.0\n\
Type=Application\n\
Name=Terminal\n\
Comment=Terminal Emulator\n\
Exec=xfce4-terminal\n\
Icon=utilities-terminal\n\
Path=/home/vncuser\n\
Terminal=false\n\
StartupNotify=true\n\
Categories=System;TerminalEmulator;\n\
' > /home/vncuser/Desktop/terminal.desktop && \
    chmod +x /home/vncuser/Desktop/terminal.desktop

# Expose VNC port for Azure Container Apps ingress
EXPOSE 5901

# Health check for Azure Container Apps
HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 \
  CMD netstat -an | grep :5901 > /dev/null || exit 1

# Set the startup command
CMD ["/home/vncuser/start-vnc.sh"]