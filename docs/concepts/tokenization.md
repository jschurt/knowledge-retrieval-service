# Tokenization (WordPiece)

## What it is
A neural network only does math with numbers; it does not understand letters. **Tokenization** turns
text into the integer sequence the model expects. A **token** is a piece of text (a word or part of a
word); the **tokenizer** splits text into tokens and maps each to an integer **id** using a fixed
dictionary (`vocab.txt`).

## Tokenizer families (they are model-specific)
Each model family has its OWN tokenization scheme, and the tokenizer MUST match the model (they are a
matched pair). "BertTokenizer" means "the tokenization scheme the BERT family uses". Common families:

| Tokenizer | Algorithm | Used by | Hallmark |
|---|---|---|---|
| **BERT** (WordPiece) | WordPiece | BERT, bge (ours), many embedding models | `##` sub-word prefix, `[CLS]`/`[SEP]` |
| **GPT / Tiktoken** | Byte-Pair Encoding (BPE) | GPT / OpenAI LLMs | byte-level, no `[CLS]` |
| **SentencePiece** | Unigram/BPE | LLaMA, T5, e5 | `_` marks spaces; good for multilingual |
| **RoBERTa** | BPE variant | RoBERTa | GPT-like BPE |

The model dictates the family. Our model `bge-small-en-v1.5` is a BERT architecture
(`config.json`: `model_type: bert`), so it requires the **BERT/WordPiece** tokenizer — not a choice,
a compatibility requirement. (Note: the e5 model we rejected uses SentencePiece, which is harder to
support in .NET; choosing bge gave us the well-supported `BertTokenizer`.)

## WordPiece (used by BERT / bge)
WordPiece splits rare words into known sub-pieces so the model can handle any word from a fixed
vocabulary. A `##` prefix means "this continues the previous piece".

```
"install the compressor"
   -> tokens: ["install", "the", "compress", "##or"]
   -> ids:    [ 19081,    1996,   17953,      2953  ]
```
Special tokens are added: `[CLS]` (id 101) at the start and `[SEP]` (id 102) at the end. Text is
lowercased first if the tokenizer config says so (`do_lower_case: true`).

## Why the tokenizer must match the model
The tokenizer and model are a **matched pair**. A different vocab would map words to different ids,
feeding the model numbers that mean something else -> garbage embeddings, with no error raised. Always
use the tokenizer files that ship with the model.

## Example (conceptual .NET usage)
```csharp
var tokenizer = BertTokenizer.Create(vocabPath);   // reads vocab.txt into a token->id hash map (once)
var encoded = tokenizer.Encode("install the compressor");
// encoded gives: input_ids, attention_mask, token_type_ids  (the three BERT inputs)
```
The vocab lookup is O(1) because it's a hash map — see [Dictionary and hashing](dictionary-and-hashing.md).

## In our project
We use `Microsoft.ML.Tokenizers` `BertTokenizer` with the model's `vocab.txt`
(`"tokenizer_class": "BertTokenizer"`, 30,522 tokens). It produces the three input arrays the ONNX
BERT model needs.

## Gotchas
- Inputs longer than the model's limit (512 tokens here) must be **truncated**, or the tail is lost.
- The three inputs must be provided even when trivial (token_type_ids is all zeros for single
  sentences) because the model graph declares them.
