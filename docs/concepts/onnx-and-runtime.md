# ONNX and ONNX Runtime

## What it is
- A neural network is a large set of math operations plus millions of trained numbers ("weights").
- **ONNX** (Open Neural Network Exchange) is a portable **file format** that describes a neural
  network independently of the framework that created it. Think "the PDF of neural networks": a model
  trained in Python/PyTorch can be exported to ONNX and then run anywhere, including .NET, with no
  Python.
- **ONNX Runtime** (`Microsoft.ML.OnnxRuntime`) is the **engine** that loads an `.onnx` file and
  executes it (on CPU by default). It loads the weights into memory once, then runs inputs many times.

## Why it matters
It lets us run a real ML model **locally and offline**, inside a .NET process, without installing
Python or shipping a heavy runtime. That fits our constraint: the production server (IIS) has only the
.NET runtime and cannot install extra software.

## Example (shape of usage)
```csharp
using var session = new InferenceSession("model_quantized.onnx");  // loads graph + weights once
// build input tensors (numbers) ...
using var results = session.Run(inputs);                            // runs the network
// read output tensors (numbers) ...
```
`InferenceSession` holds native memory (the weights), so it is `IDisposable`
(see [IDisposable](idisposable.md)) and is built once and reused
(see [dependency injection & lifetimes](dependency-injection-lifetimes.md)).

## External weights
Large models split into two files: `model.onnx` (the graph = which operations, in what order) and
`model.onnx_data` (the weights). The graph references the weights file by name, so both must sit
together with the exact names.

## Quantization
Weights can be stored as int8 (8-bit) instead of float32 (32-bit): ~4x smaller and a bit faster on
CPU, with a small, usually negligible precision loss. Our model uses the int8 quantized variant. We
can switch to full precision by swapping the files + the configured path; no code change.

## In our project
We run `bge-small-en-v1.5` (int8 ONNX) to turn text into 384-dimensional embedding vectors, entirely
on CPU, offline. See [Embeddings explained](../embeddings-explained.md) for the full pipeline.

## Gotchas
- ONNX Runtime ships **native** binaries; they must travel with the deploy package (not just managed
  DLLs).
- The exact input/output names and shapes are defined by how the model was exported — you must feed
  the tensors the graph expects (for BERT: input_ids, attention_mask, token_type_ids).
