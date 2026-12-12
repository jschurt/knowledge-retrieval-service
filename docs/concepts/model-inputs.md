# The model's inputs: input_ids, attention_mask, token_type_ids

An ONNX BERT model does NOT take raw text. It takes **three parallel integer lists** that describe the
same sentence from three angles. All three have the SAME length; column `i` in all three refers to the
same token.

```
tokens:          [CLS]  install  the  compressor  [SEP]
input_ids:        101    7529    1996    9800      102     <- which token (id in vocab.txt)
attention_mask:    1       1       1       1        1      <- is this a real token? (1) or padding? (0)
token_type_ids:    0       0       0       0        0      <- which sentence? (0 = first/only sentence)
```
(The word ids above are illustrative; the special-token ids 101/102 are verified from our vocab.)

This document builds up each list one at a time, with concrete examples.

---

## Special tokens (the `[...]` markers)

Some tokens do NOT come from your text — the BERT model uses them as structural markers. They are
written in square brackets to make it visually obvious they are special, not real words. They live at
fixed positions in `vocab.txt` (verified in our model):

| Token | id | Meaning | Where it goes |
|---|---|---|---|
| `[PAD]` | 0 | Padding / filler (empty slot) | fills spare positions (see attention_mask) |
| `[UNK]` | 100 | Unknown — something the tokenizer can't represent | rare with WordPiece |
| `[CLS]` | 101 | "Classification" — marks the START of the sentence | always first |
| `[SEP]` | 102 | "Separator" — marks the END of the sentence | always last |

Verified against the real file:
```
id 0   (line 1)   = [PAD]
id 100 (line 101) = [UNK]
id 101 (line 102) = [CLS]
id 102 (line 103) = [SEP]
```

### `[CLS]` matters most for us
The model is trained so that the **summary of the whole sentence** shows up at the output position of
the `[CLS]` token. That is exactly the vector we take as the embedding (see [pooling](pooling.md) —
"CLS pooling"). So `[CLS]` is both the "start marker" AND the place the sentence's meaning ends up.

### The tokenizer wraps your text automatically
You give it plain text; it adds `[CLS]` at the front and `[SEP]` at the end for you (the
`addSpecialTokens` behavior):

```
text:    install the compressor
             |  tokenizer adds [CLS] ... [SEP]
tokens:  [CLS]  install  the  compressor  [SEP]
```

---

## List 1 of 3: input_ids

**What it is:** the list of token ids — one integer per token — where each id is the 0-based line
number of that token in `vocab.txt` (so "line 1 of the file = id 0"). This is the list that actually
carries WHICH words the sentence contains.

**How it's produced:** the tokenizer splits the (lowercased) text into WordPiece tokens, looks each up
in its in-memory `token -> id` map (see [tokenization](tokenization.md) and
[Dictionary and hashing](dictionary-and-hashing.md)), and wraps the result with `[CLS]`/`[SEP]`.

**Example:**
```
text:        install the compressor
tokens:      [CLS]  install  the  compressor  [SEP]
input_ids:   [ 101,   7529,  1996,   9800,     102 ]
                ^                                ^
             start marker                     end marker
```
Each number is a position in vocab.txt. `101` is `[CLS]` because `[CLS]` sits on the line at position
101; `102` is `[SEP]`; the middle numbers are the words. (Word ids shown are illustrative; we'll see
the real ones when we run the tokenizer.)

**In our project:** the `BertTokenizer` gives us input_ids directly via `EncodeToIds(...)`, already
wrapped with `[CLS]`/`[SEP]` and truncated to our token limit. It does NOT hand us the other two lists
ready-made — we build those ourselves (next sections).

**Gotchas:**
- The ids only make sense with the matching vocab. A different vocab = different ids = garbage.
- If a word is rare, WordPiece splits it into sub-pieces (each with its own id), so the number of ids
  can be larger than the number of words.

---

## List 2 of 3: attention_mask

**What it is:** a list of 1s and 0s, the same length as input_ids. `1` = "this is a real token, pay
attention to it"; `0` = "this is filler (`[PAD]`), ignore it".

**The problem it solves — padding.** To process several texts together (a batch), the model requires
them all to have the SAME length. Texts differ in length, so the short ones are padded with `[PAD]`
(id 0) up to the longest one's length. That padding is not real content, so the attention_mask tells
the model to ignore it — otherwise the padding would contaminate the result.

**Example — two texts batched together:**
```
Text A: "install compressor"     (short -> needs padding)
Text B: "check the wiring now"    (longer)

Text A tokens:      [CLS] install compressor [SEP] [PAD]
Text A input_ids:    101   7529    9800      102    0
Text A attention:     1     1       1         1     0     <- last 0: "ignore, it's filler"

Text B tokens:      [CLS] check the wiring now [SEP]
Text B input_ids:    101  ...  ...  ...   ...  102
Text B attention:     1    1    1    1     1    1        <- all real
```

**Simplest case — a single text, no padding:** the mask is all 1s (every token is real):
```
tokens:          [CLS]  install  the  compressor  [SEP]
attention_mask:    1       1       1       1        1
```

**In our project:** the `BertTokenizer` gives us input_ids but NOT the mask ready-made, so we build it
ourselves. If we embed one text per model call (no padding), the mask is simply all 1s. If we ever
batch with padding, the mask marks each `[PAD]` position as 0.

---

## List 3 of 3: token_type_ids

**What it is:** a list marking WHICH sentence each token belongs to — `0` for the first sentence, `1`
for the second. Same length as input_ids.

**Why it exists:** BERT was trained on a task that took TWO sentences at once (predicting whether one
follows the other), so it has this input to tell sentence A from sentence B.

**In our project it is always all zeros**, because we always send a SINGLE sentence (there is no
sentence B). We still must provide it because the model's graph declares it as a required input:
```
tokens:          [CLS]  install  the  compressor  [SEP]
token_type_ids:    0       0       0       0        0     <- all 0: one sentence only
```

---

## Universal vs model-specific (important general principle)

- **attention_mask** is essentially **universal**: almost every transformer (BERT, GPT, LLaMA, ...)
  needs some way to mark real tokens vs padding, because batching different-length texts is a shared
  physical problem. The name may vary; the concept is everywhere.
- **token_type_ids** is **BERT-family-specific**: it comes from BERT's two-sentence training. Many
  other model families (e.g., GPT) don't have it.

**The general rule:** a model DECLARES exactly which inputs it expects (fixed when the model was
exported to ONNX). You must feed exactly those — you don't choose them. A BERT model declares these
three; a different model family may declare different ones. So when integrating ANY ONNX model, step
one is: "what inputs does this model expect?" We confirm our model's real inputs by inspecting the
`InferenceSession` (it lists the expected input names/shapes) rather than assuming — see
[ONNX and ONNX Runtime](onnx-and-runtime.md).

---

## The full picture (single text, no padding)

Putting all three lists together for `"install the compressor"`:
```
position:          0       1       2       3         4
tokens:          [CLS]  install  the  compressor  [SEP]
input_ids:        101    7529   1996    9800      102     <- which token
attention_mask:    1       1      1       1        1      <- all real (no padding here)
token_type_ids:    0       0      0       0        0      <- one sentence
```
These three equal-length lists are what the model receives for one text. The next step is feeding them
to the model and reading its output — see [embeddings explained](../embeddings-explained.md).

