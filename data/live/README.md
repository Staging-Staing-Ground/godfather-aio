# data/live — Live Reactions skeleton data

Schema examples for the Godfather AIO Live Reactions block.
See `../../design-live-reactions.md` for the full design.

**All lines in these files are original samples written for this skeleton**,
marked with `"sample": true` where practical. They demonstrate shape, not
final content volume. No text/assets from any reference mod are included.

Conventions:

- UTF-8 JSON, top-level `version` per file.
- Text records carry `zh` (primary) and `en`; `ko` may be added later.
- Ids are namespaced `aio.live.*`.
- Placeholders are allowlisted per context (see design §11–12); the loader
  rejects unknown placeholders rather than rendering them raw.
- `_comment` fields are skeleton-only documentation; the loader ignores them.
