#!/usr/bin/env python3
"""Paseo checks the reviewed heads, merges each PR once and tracks Pages by revision."""
import json
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

OWNER = "0n3m0r3"
PRIMARY = "rimweave"
DOCS = "rimweave-docs" if PRIMARY == "rimweave" else "rimtease"
SITE_ONLY = PRIMARY == DOCS
GH = shutil.which("gh") or "/opt/paseo-tools/bin/gh"


def require(condition, reason):
    if not condition:
        raise ValueError(reason)


def wait(reason):
    print(reason)
    sys.exit(75)  # Paseo polls again, within the step timeout.


def value(key):
    return os.environ["PLAYBOOK_INPUT_" + key.upper()].strip()


def done(summary, **outputs):
    print(json.dumps({"summary": summary, "outputs": outputs}))


def command(*args):
    result = subprocess.run(args, text=True, capture_output=True, timeout=60)
    require(result.returncode == 0, "Command failed: " + Path(args[0]).name + " " + args[1])
    return result.stdout.strip()


def api(repo, path, *args):
    result = command(GH, "api", f"repos/{OWNER}/{repo}/{path}", *args)
    return json.loads(result) if result else {}


def preflight(repo, number, sha, branch):
    require(re.fullmatch(r"[1-9][0-9]*", number), "Invalid PR number")
    require(re.fullmatch(r"[a-f0-9]{40}", sha), "Invalid head SHA")
    require(branch and branch != "main", "A dedicated branch is required")
    name = f"{OWNER}/{repo}"
    pr = api(repo, f"pulls/{number}")
    require(pr["base"]["ref"] == "main" and pr["base"]["repo"]["full_name"] == name
            and pr["head"]["repo"]["full_name"] == name and pr["head"]["ref"] == branch
            and pr["head"]["sha"] == sha, f"Unexpected source or target for {name}#{number}")
    if pr["merged"]:
        return pr["merge_commit_sha"]
    require(pr["state"] == "open" and not pr["draft"], "PR closed or draft")
    fields = "headRefOid,mergeStateStatus,reviewDecision,statusCheckRollup"
    view = json.loads(command(GH, "pr", "view", number, "-R", name, "--json", fields))
    require(view["headRefOid"] == sha, "PR changed during validation")
    require(view["reviewDecision"] in ("", None, "APPROVED"), "GitHub review pending or rejected")
    checks = view["statusCheckRollup"]
    if not checks and repo in ("rimweave", "rimtease", "rimweave-docs"):
        wait(f"Waiting for CI on {name}#{number}")
    for check in checks:
        status = check.get("state") or check.get("conclusion")
        if not status or status in ("PENDING", "EXPECTED"):
            wait(f"CI pending on {name}#{number}")
        require(status == "SUCCESS", f"Unsuccessful CI on {name}#{number}")
    if view["mergeStateStatus"] == "UNKNOWN":
        wait("GitHub is computing mergeability")
    require(view["mergeStateStatus"] == "CLEAN", f"PR not clean: {name}#{number}")
    return None


def merge(repo, number, sha):
    result = api(repo, f"pulls/{number}/merge", "--method", "PUT",
                 "-f", "sha=" + sha, "-f", "merge_method=merge")
    require(result.get("merged") and result.get("sha"), "Merge not confirmed")
    return result["sha"]


def merge_step():
    head = command("git", "rev-parse", "HEAD")
    branch = command("git", "branch", "--show-current")
    require(not command("git", "status", "--porcelain"), "Uncommitted files")
    primary = (PRIMARY, value("pr_number"), head, branch)
    docs = None
    if not SITE_ONLY:
        require(value("game_test_status") == "passed", "PC validation missing or unsuccessful")
        tested = value("tested_sha")
        require(re.fullmatch("[0-9a-f]{40}", tested), "Missing tested commit")
        command("git", "merge-base", "--is-ancestor", tested, head)
        changes = command("git", "diff", "--name-only", tested, head).splitlines()
        require(all(p == "README.md" for p in changes), "Retest changes made after PC validation")
        run_id = os.environ["PLAYBOOK_RUN_ID"]
        doc_tree = Path("/workspace") / DOCS / ".local" / "worktrees" / run_id
        if doc_tree.is_dir():
            require(not command("git", "-C", str(doc_tree), "status", "--porcelain"),
                    "Documentation has uncommitted changes")
            if value("docs_pr") == "none":
                require(not command("git", "-C", str(doc_tree), "rev-list", "origin/main..HEAD"),
                        "Missing documentation PR")
            else:
                require(command("git", "-C", str(doc_tree), "rev-parse", "HEAD") == value("docs_sha"),
                        "Documentation SHA changed")
        if value("docs_pr") != "none":
            docs = (DOCS, value("docs_pr"), value("docs_sha"), "docs/" + os.environ["PLAYBOOK_RUN_ID"])
        else:
            require(value("docs_sha") == "none", "Unpaired documentation revision")
    # Check both repositories before the first write. A restart can finish a partial pair.
    code_merge = preflight(*primary)
    doc_merge = preflight(*docs) if docs else None
    code_merge = code_merge or merge(*primary[:3])
    if docs:
        doc_merge = doc_merge or merge(*docs[:3])
    done("Merge confirmed", merged_sha=code_merge,
         site_sha=code_merge if SITE_ONLY else doc_merge or "none")


def runs(repo, workflow, sha):
    url = f"actions/workflows/{workflow}.yml/runs?head_sha={sha}&branch=main"
    return [r for r in api(repo, url)["workflow_runs"]
            if r["head_sha"] == sha and r["head_branch"] == "main"]


def check_run(items, label):
    if not items or items[0]["status"] != "completed":
        wait(f"Waiting for {label}")
    require(items[0]["conclusion"] == "success", label + " failed: " + items[0]["html_url"])
    return items[0]["html_url"]


def publish_step():
    merged_sha = value("merged_sha")
    require(re.fullmatch("[0-9a-f]{40}", merged_sha), "Invalid merge revision")
    if PRIMARY == "rimweave":
        check_run(runs(PRIMARY, "validate", merged_sha), "framework validation")
    sha = value("site_sha")
    if sha == "none":
        require(not SITE_ONLY, "Site revision required")
        return done("No site changes", publication="none")
    require(re.fullmatch("[0-9a-f]{40}", sha), "Invalid site revision")
    check_run(runs(DOCS, "validate", sha), "documentation validation")
    previous = runs(DOCS, "publish", sha)
    if not previous:
        # Keep a per-revision receipt if Actions has not indexed the new run yet.
        receipt = Path(command("git", "rev-parse", "--git-path", "pages-" + sha))
        if receipt.exists():
            wait("Waiting for the requested Pages run")
        require(api(DOCS, "git/ref/heads/main")["object"]["sha"] == sha,
                "Site main changed. Verify the newer publication before continuing.")
        command(GH, "workflow", "run", "publish.yml", "-R", OWNER + "/" + DOCS, "--ref", "main")
        receipt.touch()
        wait("Pages requested for " + sha)
    url = check_run(previous, "Pages")
    done("Pages verified for " + sha, publication=url)


def main():
    step = os.environ["PLAYBOOK_STEP_ID"]
    if step == "pin_revision":
        done("Pin PC test input", tested_sha=command("git", "rev-parse", "HEAD"))
    elif step == "merge":
        merge_step()
    elif step == "publish":
        publish_step()
    else:
        raise ValueError("Unknown delivery step")


if __name__ == "__main__":
    try:
        main()
    except (ValueError, KeyError, OSError, subprocess.TimeoutExpired) as error:
        sys.exit(str(error))
