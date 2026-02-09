FROM mcr.microsoft.com/dotnet/sdk:10.0

# Install common utilities and create non-root user for devcontainer
ARG USERNAME=vscode
ARG USER_UID=1000
ARG USER_GID=$USER_UID

RUN apt-get update && export DEBIAN_FRONTEND=noninteractive \
    && apt-get -y install --no-install-recommends \
        git \
        curl \
        wget \
        ca-certificates \
        gnupg \
        lsb-release \
        sudo \
        openssh-client \
        less \
        procps \
        vim \
        nano \
    && apt-get autoremove -y && apt-get clean -y && rm -rf /var/lib/apt/lists/*

# Create the vscode user (handle case where GID/UID may already exist)
RUN <<EOF
    set -e
    if getent group $USER_GID > /dev/null 2>&1; then
        groupmod -n $USERNAME $(getent group $USER_GID | cut -d: -f1) 2>/dev/null || true
    else
        groupadd --gid $USER_GID $USERNAME
    fi
    if getent passwd $USER_UID > /dev/null 2>&1; then
        usermod -l $USERNAME -d /home/$USERNAME -m $(getent passwd $USER_UID | cut -d: -f1) 2>/dev/null || true
    else
        useradd --uid $USER_UID --gid $USER_GID -m $USERNAME
    fi
    echo "$USERNAME ALL=(root) NOPASSWD:ALL" > /etc/sudoers.d/$USERNAME
    chmod 0440 /etc/sudoers.d/$USERNAME
EOF

# Set the default user
USER $USERNAME

# Install Aspire CLI
RUN curl -sSL https://aspire.dev/install.sh | bash
