# GCP VM Docker Compose Deploy

This setup runs the whole backend stack on one VM:

- `sec_db`: PostgreSQL 16
- `sec_mosquitto`: MQTT broker
- `sec_backend`: ASP.NET Core backend
- `sec_caddy`: HTTPS reverse proxy with Let's Encrypt

## VM checklist

Use an Ubuntu VM and open firewall ports:

- `80/tcp` and `443/tcp` for HTTPS
- `1883/tcp` only if ESP32 devices connect to MQTT over the public internet

Point your domain DNS `A` record to the VM external IP before starting Caddy.

## First deploy

```bash
sudo apt-get update
sudo apt-get install -y ca-certificates curl git
sudo install -m 0755 -d /etc/apt/keyrings
sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
sudo chmod a+r /etc/apt/keyrings/docker.asc
echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $(. /etc/os-release && echo "$VERSION_CODENAME") stable" | sudo tee /etc/apt/sources.list.d/docker.list > /dev/null
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
```

Copy `.env.example` to `.env`, then replace every placeholder secret.

Create the Mosquitto password file:

```bash
set -a
. ./.env
set +a
touch deploy/mosquitto/passwd
docker run --rm -v "$PWD/deploy/mosquitto:/mosquitto/config" eclipse-mosquitto:2 mosquitto_passwd -b /mosquitto/config/passwd "$MQTT_USERNAME" "$MQTT_PASSWORD"
```

Put your Firebase service account at:

```text
backend/deploy/secrets/firebase-service-account.json
```

Start the stack:

```bash
docker compose up -d --build
docker compose logs -f sec_backend
```

## Useful commands

```bash
docker compose ps
docker compose logs -f sec_caddy
docker compose logs -f sec_mosquitto
docker compose restart sec_backend
docker compose down
```

PostgreSQL and uploaded images are stored in Docker volumes, so `docker compose down` does not delete them. Avoid `docker compose down -v` unless you intentionally want to delete production data.
