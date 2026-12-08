"""Build the GitHub release body from CHANGELOG.md / CHANGELOG.zh-CN.md (same layout as ok-wuthering-waves).

Each changelog has one `## vX.Y.Z (date)` section per release; the section matching --tag is copied into the
release notes. When neither changelog has the tag, the commit subjects since the previous tag are used instead.
"""
from __future__ import annotations

import argparse
import os
import subprocess
from pathlib import Path

DOWNLOAD_SECTION = (
    "### 下载 / Downloads\n\n"
    "* `OK-Manager-{tag}-setup.exe`：完整安装包，首次安装请下载此文件 / Full installer for a new install\n"
    "* `OK-Manager-{tag}-update.7z`：更新包，供 OK-Manager 应用内更新使用 / Update-only package used by the in-app updater\n\n"
    "国内下载：[Mirror酱](https://mirrorchyan.com/zh/projects?rid=ok-manager&source=ok-manager_release)（需 CDK） · "
    "[百度网盘](https://pan.baidu.com/s/1j68lElVCta4rlGf4U7X0-Q?pwd=s87t)（提取码 s87t） · "
    "[夸克网盘](https://pan.quark.cn/s/97a3a3e5cad1)。网盘中为 v0.1.27 安装包，安装后可在「设置」中检查更新到最新版。"
)


def _normalize_version_token(token: str) -> str:
    cleaned = token.strip().strip("[]")
    return cleaned[1:] if cleaned[:1] in ("v", "V") else cleaned


def extract_changelog_section(changelog_text: str, tag: str) -> str | None:
    """Return the markdown body of the `## <tag>` section, or None."""
    target = _normalize_version_token(tag)
    if not target:
        return None

    capturing = False
    captured: list[str] = []
    for line in changelog_text.splitlines():
        if line.startswith("## "):
            if capturing:
                break
            rest = line[3:].strip()
            if rest and _normalize_version_token(rest.split(maxsplit=1)[0]) == target:
                capturing = True
            continue
        if capturing:
            if line.startswith("# "):
                break
            captured.append(line)

    if not capturing:
        return None
    body = "\n".join(captured).strip()
    return body or None


def read_changelog_section(path: Path, tag: str) -> str | None:
    if not path.is_file():
        return None
    return extract_changelog_section(path.read_text(encoding="utf-8"), tag)


def commits_since_previous_tag(tag: str) -> str:
    """Commit subjects between the previous tag and `tag` (empty when git is unavailable)."""
    try:
        previous = subprocess.run(
            ["git", "describe", "--tags", "--abbrev=0", f"{tag}^"],
            capture_output=True, text=True, encoding="utf-8", check=True,
        ).stdout.strip()
        rev_range = f"{previous}..{tag}"
    except (subprocess.CalledProcessError, OSError):
        rev_range = tag
    try:
        log = subprocess.run(
            ["git", "log", "--no-merges", "--format=- %s", rev_range],
            capture_output=True, text=True, encoding="utf-8", check=True,
        ).stdout.strip()
    except (subprocess.CalledProcessError, OSError):
        return ""
    return log


def build_release_notes(tag: str, en_changelog: Path, zh_changelog: Path, fallback_changes: str = "") -> str:
    sections: list[str] = []

    zh_notes = read_changelog_section(zh_changelog, tag)
    en_notes = read_changelog_section(en_changelog, tag)
    # Chinese first: the in-app updater shows the "更新日志 (中文)" section.
    if zh_notes:
        sections.append(f"### 更新日志 (中文)\n\n{zh_notes}")
    if en_notes:
        sections.append(f"### Changelog (English)\n\n{en_notes}")
    if not zh_notes and not en_notes and fallback_changes.strip():
        sections.append(f"### 更新日志\n\n{fallback_changes.strip()}")

    sections.append(DOWNLOAD_SECTION.format(tag=tag))
    return "\n\n".join(sections) + "\n"


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Generate GitHub release notes from changelogs.")
    parser.add_argument("--tag", default=os.environ.get("RELEASE_TAG", ""), help="Release tag (e.g. v1.2.3)")
    parser.add_argument("--output", default="release_notes.md")
    parser.add_argument("--en-changelog", default="CHANGELOG.md")
    parser.add_argument("--zh-changelog", default="CHANGELOG.zh-CN.md")
    parser.add_argument("--require-changelog", action="store_true",
                        help="Fail when neither changelog has a section for the tag")
    args = parser.parse_args(argv)

    en_path, zh_path = Path(args.en_changelog), Path(args.zh_changelog)
    has_section = bool(read_changelog_section(en_path, args.tag) or read_changelog_section(zh_path, args.tag))
    if args.require_changelog and not has_section:
        print(f"error: no '## {args.tag}' section in {zh_path} or {en_path}")
        return 1

    fallback = "" if has_section else commits_since_previous_tag(args.tag)
    Path(args.output).write_text(build_release_notes(args.tag, en_path, zh_path, fallback), encoding="utf-8")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
