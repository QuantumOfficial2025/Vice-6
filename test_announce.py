import hashlib
import json
import unittest
import announce as a


class ReleaseTests(unittest.TestCase):
    def setUp(self):
        tag = "v3.1.0"
        files = {"Vice-6-Setup-3.1.0.exe": b"MZlauncher", "Quantum-0.2-win64.zip": b"PKruntime"}
        sha = lambda data: hashlib.sha256(data).hexdigest()
        files["SHA256SUMS.txt"] = "".join(f"{sha(data)}  {n}\r\n" for n, data in files.items()).encode()
        self.files = files
        self.download = lambda url, size: files[url.split("/")[-1]]
        self.release = dict(tag_name=tag, draft=False, prerelease=False, published_at="2026-12-16T20:00:00Z",
            body="@everyone\n" + "🎮" * 4500, html_url=a.BASE+"/releases/tag/"+tag,
            assets=[dict(name=n, state="uploaded", size=len(d), digest="sha256:"+sha(d),
                browser_download_url=f"{a.BASE}/releases/download/{tag}/{n}") for n,d in files.items()])

    def test_payload(self):
        p = a.prepare(self.release, self.download)
        self.assertEqual(p["allowed_mentions"], {"parse":[]})
        self.assertLess(len(p["embeds"][0]["description"].encode("utf-16-le")), 8192)
        buttons = p["components"][0]["components"]
        self.assertEqual(len(buttons), 4)
        self.assertTrue(all(b["style"] == 5 and b["url"].startswith(a.BASE) for b in buttons))
        self.assertTrue(buttons[0]["url"].endswith("/v3.1.0/Vice-6-Setup-3.1.0.exe"))
        self.assertEqual(buttons[2]["url"], a.BASE+"/releases/latest")

    def test_invalid_release(self):
        for changes in (dict(draft=True), dict(prerelease=True), dict(tag_name="bad"), dict(assets=[])):
            with self.assertRaises(ValueError):
                a.prepare(dict(self.release, **changes), self.download)
        self.files["Quantum-0.2-win64.zip"] = b"PKchanged"
        with self.assertRaises(ValueError):
            a.prepare(self.release, self.download)

    def test_delivery(self):
        sent = []
        dest = {"channel_id":"wrong", "guild_id":a.GUILD}
        class Fake:
            def __init__(self, host, timeout):
                self.status = 200
            def request(self, method, path, data, headers):
                self.obj = dest
                if method == "POST":
                    sent.append((path, json.loads(data)))
                    self.obj = dict(dest, id="123", components=[1])
            def getresponse(self): return self
            def read(self): return json.dumps(self.obj).encode()
            def close(self): pass
        payload = a.prepare(self.release, self.download)
        url = "https://discord.com/api/" + "webhooks/1/fixture"
        for bad in ("", "https://invalid.example/", url):
            with self.assertRaises(ValueError):
                a.send(payload, bad, Fake)
        self.assertFalse(sent)
        dest["channel_id"] = a.CHANNEL
        a.send(payload, url, Fake)
        self.assertEqual(len(sent), 1)
        self.assertIn("?wait=true&with_components=true", sent[0][0])
        self.assertEqual(sent[0][1], payload)


if __name__ == "__main__":
    unittest.main()
