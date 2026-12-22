# Qwen3-0.6B-Base files for LAB-007

LAB-007 reads the files of [Qwen/Qwen3-0.6B-Base](https://huggingface.co/Qwen/Qwen3-0.6B-Base) at revision `da87bfb608c14b7cf20ba1ce41287e8de496c0cd` from this folder ([ADR-010](../../docs/decisions/ADR-010.md)). Only the script, the manifest and this file are in Git; the downloaded files (1.2 GB) are ignored.

With Docker Compose, the `model-files-init` service runs the script at every start, with this folder mounted writable ([ADR-013](../../docs/decisions/ADR-013.md)). Without Docker, from the repository root, with Node.js 24:

```bash
node models/qwen3-0.6b-base/prepare_model.mjs           # download what is missing, then check every file
node models/qwen3-0.6b-base/prepare_model.mjs --check   # check the files already here, without network access
```

- `manifest.json` lists each file with its size and SHA-256. The script downloads a file to `<name>.partial`, checks both, and only then renames it; a file that does not match is never kept.
- The model is licensed under Apache-2.0; its `LICENSE` is downloaded next to the weights. The weights are not part of this repository.
- The API reads this folder (`TokenEmbeddings:ModelDirectory`; Compose mounts it read-only at `/models/qwen3-0.6b-base`) and never writes to it or downloads anything. Only `model-files-init` writes to it.
- The SHA-256 of `model.safetensors` matches the value Hugging Face shows for this revision (checked on 2026-12-14). The other hashes come from the download of 2026-12-14, which the script verified on its first run.
