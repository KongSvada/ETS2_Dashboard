#!/usr/bin/env bash
# Lager signeringsnøkkelen for Android-appen ÉN gang. Kjør på en PC med Java (keytool).
# Legg så de fire verdiene inn som "Repository secrets" på GitHub (Settings → Secrets and variables → Actions).
set -euo pipefail
PASS=$(LC_ALL=C tr -dc 'A-Za-z0-9' < /dev/urandom | head -c 24)
keytool -genkeypair -v -keystore ets2dashboard.keystore -alias ets2dashboard -keyalg RSA -keysize 2048 -validity 36500 \
  -storepass "$PASS" -keypass "$PASS" -dname "CN=ETS2_Dashboard, O=kongsvada, C=NO"
echo
echo "ANDROID_KEYSTORE_BASE64 = (innholdet i ets2dashboard.keystore.b64)"
base64 -w0 ets2dashboard.keystore > ets2dashboard.keystore.b64 2>/dev/null || base64 ets2dashboard.keystore > ets2dashboard.keystore.b64
echo "ANDROID_KEYSTORE_PASSWORD = $PASS"
echo "ANDROID_KEY_ALIAS = ets2dashboard"
echo "ANDROID_KEY_PASSWORD = $PASS"
echo
echo "Ta vare på ets2dashboard.keystore og passordet. Ikke legg dem i repoet."
