"""Publish one Vice 6 release embed. No Discord credentials are needed to prepare it."""
import hashlib
import json
import os
from pathlib import Path
import re
import sys
from urllib.request import Request, urlopen
from http.client import HTTPSConnection
from urllib.parse import urlsplit
from time import sleep

REPO = "QuantumOfficial2025/Vice-6"
BASE = "https://github.com/" + REPO
GUILD = "1582547237500882946"
CHANNEL = "1582919180229812365"


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def fetch(url, size):
    for attempt in range(4):
        try:
            with urlopen(Request(url, headers={"User-Agent": "Vice6-release-check"}), timeout=35) as response:
                require(response.url.startswith("https://"), "Unexpected protocol")
                return response.read(size + 1)
        except OSError:
            if attempt == 3:
                raise
            sleep(4 * (attempt + 1))


def prepare(release, download=fetch):
    tag = release["tag_name"]
    require(not release["draft"] and not release["prerelease"] and
            re.fullmatch(r"v\d+\.\d+\.\d+", tag), "Expected a stable Vice 6 release")
    version = tag[1:]
    page = f"{BASE}/releases/tag/{tag}"
    require(release["html_url"] == page, "Unexpected release URL")
    assets = {a["name"]: a for a in release["assets"]}
    quantum, = [n for n in assets if re.fullmatch(r"Quantum-\d+\.\d+(?:\.\d+)?-win64\.zip", n)]
    setup = f"Vice-6-Setup-{version}.exe"
    sums = "SHA256SUMS.txt"
    urls = {}
    hashes = {}
    for name in (sums, setup, quantum):
        a = assets[name]
        url = f"{BASE}/releases/download/{tag}/{name}"
        require(a["browser_download_url"] == url and a["state"] == "uploaded", "Asset unavailable")
        require(0 < a["size"] <= (4096 if name == sums else 256 * 1024**2), "Invalid asset size")
        data = download(url, a["size"])
        digest = hashlib.sha256(data).hexdigest()
        require(len(data) == a["size"] and a["digest"] == "sha256:" + digest, "GitHub digest mismatch")
        if name == sums:
            manifest = data.decode("ascii").splitlines()
        else:
            require(data.startswith(b"MZ" if name == setup else b"PK"), "Unexpected file format")
            require(f"{digest}  {name}" in manifest, "Release checksum mismatch")
        urls[name], hashes[name] = url, digest

    notes = (release.get("body") or "").strip() or "See the release page for details."
    notes = notes.replace("@", "@\u200b")
    if len(notes.encode("utf-16-le")) > 6000:
        notes = notes.encode("utf-16-le")[:5900].decode("utf-16-le", "ignore") + "\n… See full notes below."
    logo = f"https://raw.githubusercontent.com/{REPO}/{tag}/Vice-6-Discord.png"
    links = [("Download installer", urls[setup]), ("Release notes", page),
             ("Latest release", BASE + "/releases/latest"), ("All releases", BASE + "/releases")]
    return {
        "username": "Vice 6 Releases", "avatar_url": logo,
        "allowed_mentions": {"parse": []},
        "embeds": [{
            "title": f"Vice 6 {version} is available", "url": page, "color": 0xFF785B,
            "description": notes, "thumbnail": {"url": logo},
            "fields": [
                {"name": "Windows x64", "value": "%.1f MiB" % (assets[setup]["size"] / 1048576), "inline": True},
                {"name": "Quantum", "value": quantum.split("-")[1], "inline": True},
                {"name": "Verification", "value": "[SHA-256 checksums](" + urls[sums] + ")", "inline": True}
            ],
            "footer": {"text": "Vice 6 Community Edition  •  DriizzyyB"},
            "timestamp": release["published_at"]
        }],
        "components": [{"type": 1, "components": [
            {"type": 2, "style": 5, "label": label, "url": url} for label, url in links
        ]}]
    }


def send(payload, secret, connect=HTTPSConnection):
    require(re.fullmatch(r"https://discord\.com/api/(?:v10/)?webhooks/\d+/[A-Za-z0-9._-]+", secret), "Set DISCORD_RELEASE_WEBHOOK in GitHub Actions secrets")
    path = urlsplit(secret).path.replace("/api/webhooks/", "/api/v10/webhooks/")
    def request(method, suffix="", body=None):
        conn = connect("discord.com", timeout=20)
        try:
            conn.request(method, path + suffix, body, {"Content-Type": "application/json", "User-Agent": "Vice6-Releases/1"})
            response = conn.getresponse()
            require(response.status == 200, "Discord returned HTTP " + str(response.status))
            return json.loads(response.read())
        finally:
            conn.close()

    dest = request("GET")
    require(dest.get("guild_id") == GUILD and dest.get("channel_id") == CHANNEL, "Wrong Discord destination")
    result = request("POST", "?wait=true&with_components=true", json.dumps(payload).encode())
    require(result.get("channel_id") == CHANNEL and result.get("id"), "Discord did not confirm delivery")
    print("Discord confirmed delivery to the configured channel.")
    if not result.get("components"):
        print("::warning::Discord omitted buttons. Do not resend this release.")


if __name__ == "__main__":
    out = Path(os.environ["RUNNER_TEMP"]) / "vice6-announcement.json"
    if sys.argv[1:] == ["prepare"]:
        event = json.loads(Path(os.environ["GITHUB_EVENT_PATH"]).read_text(encoding="utf-8"))
        require(event["repository"]["full_name"] == REPO, "Unexpected repository")
        out.write_text(json.dumps(prepare(event["release"])), encoding="utf-8")
        print("Verified installer, runtime, and checksums.")
    elif sys.argv[1:] == ["send"]:
        try:
            send(json.loads(out.read_text(encoding="utf-8")), os.environ.get("DISCORD_RELEASE_WEBHOOK", "").strip())
        except ValueError as err:
            sys.exit(str(err) if type(err) is ValueError else "Invalid Discord response")
        except Exception:
            sys.exit("Discord request failed. Check the channel before retrying.")
    else:
        sys.exit("Use prepare or send")
