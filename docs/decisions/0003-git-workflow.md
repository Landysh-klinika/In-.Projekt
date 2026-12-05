# 0003. Git workflow

- **Status:** Accepted
- **Date:** 2026-12-05
- **Related:** 0002

## Context

The project owner set rules for working with git.

## Decision

- Commits are made **only with explicit permission** of the project owner, each time.
- Work and commits happen **only in the `dev` branch**. No commits to `main` or other branches.
- Commit messages are in **English**.
- **No AI co-authorship**: no `Co-Authored-By: Claude …` trailers or other AI attribution in commits
  or pull requests.
- Pushing, merging, rebasing and history rewrites also require explicit permission.

## Consequences

- At the end of a piece of work the changes are left uncommitted and a commit is proposed; the owner
  decides.
- These rules are duplicated in `CLAUDE.md` so they apply in every session.
