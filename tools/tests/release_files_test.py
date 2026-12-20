"""Structure tests for the release workflow and its config (change 0007, M4).

Reads .github/workflows/*.yml, src/Game/export_presets.cfg and src/Game/project.godot as files: no network, no Actions. The scripts' own
behaviour is tested by the bash cases in tools/tests/run.sh. Stdlib unittest and PyYAML.
Usage: python3 tools/tests/release_files_test.py
"""

import fnmatch
import re
import unittest
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[2]
WORKFLOWS = ROOT / ".github" / "workflows"
RELEASE = WORKFLOWS / "release.yml"
SHA_PIN = re.compile(r"^[^@\s]+@[0-9a-f]{40}$")
EXPORT_OR_RELEASE = re.compile(
    r"--export-(release|debug|pack|patch)|gh\s+release|git\s+tag\s+(?!-l\b|--list\b)\S|git\s+push\b[^\n]*\btags?\b|release/publish\.sh"
)


def load(path):
    return yaml.safe_load(path.read_text(encoding="utf-8"))


def triggers(workflow):
    # PyYAML reads the key `on` as the boolean True (YAML 1.1).
    return workflow.get("on", workflow.get(True))


def steps_of(job):
    return job.get("steps", [])


def job_text(job):
    """The job's definition as one string, to search it."""
    return yaml.safe_dump(job)


class ReleaseWorkflowTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.text = RELEASE.read_text(encoding="utf-8")
        cls.wf = load(RELEASE)
        cls.jobs = cls.wf["jobs"]

    def needs(self, name):
        n = self.jobs[name].get("needs", [])
        return {n} if isinstance(n, str) else set(n)

    # AC4: the only trigger is workflow_dispatch
    def test_only_trigger_is_workflow_dispatch(self):
        self.assertEqual(set(triggers(self.wf)), {"workflow_dispatch"})

    # AC4, AC8, AC9 and the branch and dry-run inputs
    def test_inputs(self):
        inputs = triggers(self.wf)["workflow_dispatch"]["inputs"]
        self.assertEqual(set(inputs), {"branch", "prerelease", "dry_run"})
        self.assertEqual((inputs["branch"]["type"], inputs["branch"]["default"]), ("string", "main"))
        self.assertEqual((inputs["prerelease"]["type"], inputs["prerelease"]["default"]), ("boolean", True))
        self.assertEqual((inputs["dry_run"]["type"], inputs["dry_run"]["default"]), ("boolean", False))

    def test_no_input_takes_a_version(self):
        for name in triggers(self.wf)["workflow_dispatch"]["inputs"]:
            self.assertNotIn("version", name.lower())

    def test_five_jobs(self):
        self.assertEqual(list(self.jobs), ["version", "export", "smoke-linux", "smoke-windows", "publish"])

    # AC11: the publish job needs both smoke jobs; the smoke jobs need the export
    def test_publish_needs_both_smoke_jobs(self):
        self.assertTrue({"version", "smoke-linux", "smoke-windows"} <= self.needs("publish"))
        for smoke in ("smoke-linux", "smoke-windows"):
            self.assertTrue({"version", "export"} <= self.needs(smoke))
        self.assertIn("version", self.needs("export"))

    def test_publish_is_skipped_on_a_dry_run(self):
        self.assertIn("!inputs.dry_run", str(self.jobs["publish"]["if"]))
        for name in self.jobs:
            if name != "publish":
                self.assertNotIn("dry_run", job_text(self.jobs[name]), name)

    def test_the_tag_and_the_release_are_made_only_in_publish(self):
        for name, job in self.jobs.items():
            body = job_text(job)
            if name == "publish":
                self.assertIn("tools/release/publish.sh", body)
            else:
                self.assertIsNone(EXPORT_OR_RELEASE.search(body.replace("--export-release", "")), name)
                self.assertNotIn("publish.sh", body, name)
        self.assertNotRegex(self.text, r"git\s+push|git\s+tag\s+(?!-l\b|--list\b)\S")
        publish = (ROOT / "tools/release/publish.sh").read_text(encoding="utf-8")
        self.assertIn("gh release create", publish)
        self.assertIn("--target", publish)

    # Policy: permissions and secrets
    def test_permissions_read_only_except_publish(self):
        self.assertEqual(self.wf["permissions"], {"contents": "read"})
        for name, job in self.jobs.items():
            if name == "publish":
                self.assertEqual(job["permissions"], {"contents": "write"})
            else:
                self.assertNotIn("permissions", job, name)

    def test_only_github_token_is_used(self):
        self.assertEqual(set(re.findall(r"secrets\.(\w+)", self.text)), {"GITHUB_TOKEN"})
        self.assertNotIn("secrets: inherit", self.text)

    def test_concurrency_never_cancels(self):
        self.assertEqual(self.wf["concurrency"], {"group": "release", "cancel-in-progress": False})

    # AC14: every action is local or pinned by a full commit SHA, with the tag in a comment
    def test_every_action_is_pinned_by_sha(self):
        uses = [s["uses"] for job in self.jobs.values() for s in steps_of(job) if "uses" in s]
        self.assertTrue(uses)
        for u in uses:
            self.assertTrue(u.startswith("./") or SHA_PIN.match(u), f"unpinned action: {u}")
        for line in self.text.splitlines():
            m = re.search(r"uses:\s*(\S+)(.*)", line)
            if m and not m.group(1).startswith("./"):
                self.assertRegex(m.group(2), r"#\s*v\d+", f"no '# vN' comment: {line.strip()}")

    # Every job after the first builds the commit the version job resolved
    def test_every_job_checks_out_the_resolved_sha(self):
        for name, job in self.jobs.items():
            if name == "version":
                continue
            self.assertIn("version", self.needs(name), name)
            checkouts = [s for s in steps_of(job) if str(s.get("uses", "")).startswith("actions/checkout@")]
            self.assertEqual(len(checkouts), 1, name)
            self.assertEqual(checkouts[0]["with"]["ref"], "${{ needs.version.outputs.sha }}", name)
        version_checkout = steps_of(self.jobs["version"])[0]
        self.assertEqual(version_checkout["with"]["fetch-depth"], 0)

    def test_checkouts_keep_no_credentials(self):
        for name, job in self.jobs.items():
            for s in steps_of(job):
                if str(s.get("uses", "")).startswith("actions/checkout@"):
                    self.assertIs(s["with"]["persist-credentials"], False, name)

    # Untrusted input never goes into a script directly
    def test_inputs_reach_scripts_through_env(self):
        for name, job in self.jobs.items():
            for s in steps_of(job):
                self.assertNotRegex(s.get("run", ""), r"\$\{\{\s*(inputs|github\.event)", f"{name}: input in a run script")

    # AC13: Godot and the templates come from fetch_godot.sh and version.env, with no version literal here
    def test_godot_comes_from_fetch_godot(self):
        self.assertIn("tools/fetch_godot.sh --templates", self.text)
        self.assertIn("tools/fetch_godot.sh)", self.text)
        self.assertIn("./.github/actions/setup-stack", self.text)
        self.assertIn("tools/release/check_upstream_sums.sh", self.text)
        env = dict(
            line.split("=", 1)
            for line in (ROOT / "tools/godot/version.env").read_text(encoding="utf-8").splitlines()
            if "=" in line
        )
        self.assertNotIn(env["GODOT_VERSION"], self.text)
        self.assertNotIn(env["GODOT_VERSION"].split("-")[0], self.text)
        self.assertNotRegex(self.text, r"\b[0-9]+\.[0-9]+\.[0-9]+-(stable|rc|beta|dev)")
        self.assertNotRegex(self.text, r"[Gg]odot_v[0-9]")
        self.assertNotRegex(self.text, r"GODOT_VERSION\s*[:=]\s*[0-9]")

    # AC15: both exports are release exports
    def test_exports_are_release_exports(self):
        self.assertIn('--export-release "Windows Desktop"', self.text)
        self.assertIn('--export-release "Linux"', self.text)
        self.assertNotIn("--export-debug", self.text)
        self.assertNotIn("--export-pack", self.text)

    # AC10, AC3: each smoke job runs on its own OS, takes .NET away first, then runs the smoke test
    def test_smoke_jobs(self):
        for name, runner, exe in (
            ("smoke-linux", "ubuntu-latest", "PcShop.x86_64"),
            ("smoke-windows", "windows-latest", "PcShop.console.exe"),
        ):
            job = self.jobs[name]
            self.assertEqual(job["runs-on"], runner)
            body = "\n".join(s.get("run", "") for s in steps_of(job))
            self.assertIn(exe, body)
            self.assertIn("tools/release/hide_dotnet.sh", body)
            self.assertIn("tools/release/smoke.sh", body)
            self.assertLess(body.index("hide_dotnet.sh"), body.index("smoke.sh"))
        self.assertIn("xvfb-run", "\n".join(s.get("run", "") for s in steps_of(self.jobs["smoke-linux"])))
        self.assertIn("tools/ci_packages.sh", "\n".join(s.get("run", "") for s in steps_of(self.jobs["smoke-linux"])))
        # a real renderer, never --headless, in the smoke jobs
        for name in ("smoke-linux", "smoke-windows"):
            self.assertNotIn("--headless", job_text(self.jobs[name]))

    def test_export_job_packages_and_checks_both_zips(self):
        body = "\n".join(s.get("run", "") for s in steps_of(self.jobs["export"]))
        for needed in ("package.sh", "check_zip.sh", "windows linux"):
            self.assertIn(needed, body)

    # AC20: no installer step
    def test_no_installer_step(self):
        self.assertNotRegex(self.text.lower(), r"installer|nsis|makensis|\.msi\b|wix|signtool|codesign")


class OtherWorkflowsTest(unittest.TestCase):
    # AC5: no workflow other than the release workflow exports or releases
    def test_no_other_workflow_exports_or_releases(self):
        others = [p for p in sorted(WORKFLOWS.glob("*.yml")) if p != RELEASE]
        self.assertTrue(others)
        for path in others:
            found = EXPORT_OR_RELEASE.search(path.read_text(encoding="utf-8"))
            self.assertIsNone(found, f"{path.name}: {found and found.group(0)}")

    def test_release_workflow_is_the_only_one_with_workflow_dispatch_only(self):
        # AC4 over .github/workflows/: nothing else may be a second way to release, and release.yml has no other trigger
        self.assertEqual(set(triggers(load(RELEASE))), {"workflow_dispatch"})


class PresetsTest(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.cfg = (ROOT / "src" / "Game" / "export_presets.cfg").read_text(encoding="utf-8")
        cls.presets = re.split(r"(?m)^\[preset\.\d+\]\s*$", cls.cfg)[1:]

    def presets_named(self):
        return {re.search(r'(?m)^name="([^"]+)"', p).group(1): p for p in self.presets}

    # AC1
    def test_windows_and_linux_presets_are_x86_64(self):
        named = self.presets_named()
        self.assertEqual(set(named), {"Windows Desktop", "Linux"})
        self.assertIn('platform="Windows Desktop"', named["Windows Desktop"])
        self.assertIn('platform="Linux"', named["Linux"])
        for name, body in named.items():
            self.assertIn('binary_format/architecture="x86_64"', body, name)

    # AC20
    def test_no_code_signing(self):
        for name, body in self.presets_named().items():
            self.assertNotIn("codesign/enable=true", body, name)
        self.assertIn("codesign/enable=false", self.presets_named()["Windows Desktop"])

    @staticmethod
    def filter_of(body, key):
        found = re.search(rf'(?m)^{key}="([^"]*)"', body)
        return [pattern.strip() for pattern in found.group(1).split(",") if pattern.strip()]

    # 0019 AC21: the parts' data files and models are in the exported game, in both presets. Godot exports every resource of the project
    # except what exclude_filter names (and the data file the game reads, data/first_job.json, goes in by the same rule, so a part.json does too).
    def test_neither_preset_leaves_out_a_part_or_the_data_file(self):
        shipped = sorted(
            path.relative_to(ROOT / "src" / "Game").as_posix()
            for pattern in ("part.json", "model.glb")
            for path in (ROOT / "src" / "Game" / "assets" / "parts").rglob(pattern)
        ) + ["data/first_job.json"]
        self.assertTrue(any(name.endswith("/hard-disk/hd40/part.json") for name in shipped))
        self.assertTrue(any(name.endswith("/hard-disk/hd40/model.glb") for name in shipped))
        for name, body in self.presets_named().items():
            self.assertEqual(self.filter_of(body, "include_filter"), [], f"{name}: an include filter would narrow the export")
            self.assertIn('export_filter="all_resources"', body, name)
            excluded = self.filter_of(body, "exclude_filter")
            for path in shipped:
                left_out = [pattern for pattern in excluded if fnmatch.fnmatchcase(path, pattern)]
                self.assertEqual(left_out, [], f"{name} leaves out {path}")
            # the same match does leave out what is meant to stay out of the game
            for path in ("Workbench/PartBenchWindow.cs", "scenes/part_bench.tscn", "assets/parts/base/hard-disk/hd40/README.md"):
                self.assertTrue(any(fnmatch.fnmatchcase(path, pattern) for pattern in excluded), f"{name} does not leave out {path}")

    def test_compatibility_renderer_is_unchanged(self):
        project = (ROOT / "src" / "Game" / "project.godot").read_text(encoding="utf-8")
        self.assertRegex(project, r'(?m)^renderer/rendering_method="gl_compatibility"$')


if __name__ == "__main__":
    unittest.main()
