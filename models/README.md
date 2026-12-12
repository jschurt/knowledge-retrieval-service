# Embedding model files

This service generates embeddings **locally** (no network calls at runtime) using an ONNX model
run by ONNX Runtime. The model files live here, under `bge-small-en-v1.5/`.

## Why some files are git-ignored

The model **weights** (`*.onnx`, `*.onnx_data`) are large binaries and are **not** committed to git
(see `.gitignore`). The small tokenizer/config files (`vocab.txt`, `tokenizer.json`, `config.json`,
`tokenizer_config.json`, `special_tokens_map.json`) **are** committed, because they are tiny, are
plain text, and are required to reproduce tokenization exactly.

So a fresh clone has everything except the weights, which must be re-obtained (below).

## Model: BAAI/bge-small-en-v1.5 (int8 quantized ONNX)

- Source repo: https://huggingface.co/onnx-community/bge-small-en-v1.5-ONNX
- English-only, 384-dimensional embeddings, max 512 tokens, BERT WordPiece tokenizer.
- Variant used: **int8 quantized** (`model_quantized.onnx` + `model_quantized.onnx_data`, ~32 MB)
  for a smaller/faster deploy. If search quality is insufficient, switch to full precision
  (`model.onnx` + `model.onnx_data`, ~127 MB) — swap the files and the configured path; no code change.

## How to obtain the weights (dev machine, then ship with the deploy)

```powershell
$base = "https://huggingface.co/onnx-community/bge-small-en-v1.5-ONNX/resolve/main"
$dest = "models/bge-small-en-v1.5"
Invoke-WebRequest "$base/onnx/model_quantized.onnx"      -OutFile "$dest/onnx/model_quantized.onnx"      -UseBasicParsing
Invoke-WebRequest "$base/onnx/model_quantized.onnx_data" -OutFile "$dest/onnx/model_quantized.onnx_data" -UseBasicParsing
```

The production server has no internet access, so the weights must be **packaged with the deploy**
(copied alongside the app), not downloaded on the server.

## Expected layout

```
models/bge-small-en-v1.5/
  config.json
  tokenizer.json
  tokenizer_config.json
  special_tokens_map.json
  vocab.txt
  onnx/
    model_quantized.onnx
    model_quantized.onnx_data
```
