#!/bin/bash
set -e

echo "Running one-time container setup..."


dotnet new install Aspire.ProjectTemplates --force

# Clean build artifacts and restore packages
rm -rf /workspaces/paperless-opds/artifacts/
dotnet restore /workspaces/paperless-opds/paperless-opds.slnx

# Trust HTTPS development certificates
dotnet dev-certs https --trust

# Initialize user secrets for the apphost project
cd /workspaces/paperless-opds/src/paperless-opds.apphost
dotnet user-secrets init 2>/dev/null || true

# Generate a random password for Paperless-ngx if not already set
if ! dotnet user-secrets list 2>/dev/null | grep -q 'Parameters:paperless-ngx-password'; then
    PASSWORD=$(openssl rand -base64 24)
    dotnet user-secrets set 'Parameters:paperless-ngx-password' "$PASSWORD"
    echo "Generated random Paperless-ngx password and stored in user secrets"
else
    echo "Paperless-ngx password already configured in user secrets"
fi

echo "One-time setup complete"
