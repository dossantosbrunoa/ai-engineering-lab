"""Regenerates the LAB-007 test fixtures with the model's reference implementation (Hugging Face transformers).

Development only: the lab never runs Python. Run it in the pinned image built from the Dockerfile next to this file,
with the downloaded model folder mounted read-only at /model and the fixture folder at /out (README.md in this folder):

    python generate_fixtures.py

It writes, into /out:
  golden-tokens.json       IDs from the reference tokenizer (AutoTokenizer) for every case in TOKEN_CASES
  tiny-qwen3/              a tiny random Qwen3 checkpoint (BF16 safetensors + config.json)
  tiny-reference.json      that checkpoint's hidden states 0..2 for every position of TINY_SEQUENCES
  full-reference.json      cases and token IDs for the opt-in full-model parity test
  full-reference.bin       the full model's hidden states 0..8 for those cases, little-endian float32
Nothing is chosen after looking at the outputs: the cases are fixed below.
"""

import json
import os
import platform
import struct

import tokenizers
import torch
import transformers
from transformers import AutoModelForCausalLM, AutoTokenizer, Qwen3Config, Qwen3ForCausalLM

MODEL = "/model"
OUT = "/out"
REVISION = "da87bfb608c14b7cf20ba1ce41287e8de496c0cd"
FULL_STATES = 9  # table row + layers 1..8
TINY_STATES = 3  # table row + layers 1..2 (the tiny checkpoint has 3 layers; the last entry may be normalized)

# Tokenizer cases: en, pt (accents, NFC and NFD input), emoji and partial characters, repeated pieces, spaces and
# line breaks, digits, code, special-token text, the lab's default sentences and the figure.
TOKEN_CASES = [
    "The river bank",
    "The savings bank",
    "O encosto do banco",
    "O gerente do banco",
    "The client walked to the bank today.",
    "O cliente chegou ao banco cedo.",
    "Meu notebook pegou um vírus",
    "Programação, programador e programar.",
    "café com pão",  # NFD: combining accents, normalized to NFC
    "café com pão",
    "👋🏽 Hello!",
    "日本語のテキスト",
    "the the the",
    "banco Banco BANCO",
    "  two  spaces\tand a tab",
    "line one\nline two\r\nline three",
    "In 2026, 1234567 people.",
    "1 2 1 2",
    "def add(a, b):\n    return a + b",
    '{"key": [1, 2.5, null]}',
    "<|endoftext|> end",
    "<think>reasoning</think>",
    "<|im_start|>user",
    "don't we'll they're",
    "ExecuteAsync(CancellationToken token)",
    "Tokenização divide o texto em tokens.",
    "?!...",
    " leading space",
    "trailing space ",
    "a",
]

# Token ID sequences for the tiny checkpoint (vocabulary 512): a shared prefix with different suffixes, and different
# prefixes before the same token, for the causal checks.
TINY_SEQUENCES = {
    "base": [5, 17, 99, 300, 42, 7],
    "changed-suffix": [5, 17, 99, 300, 11, 480],
    "changed-prefix": [6, 17, 99, 300, 42, 7],
    "repeated": [42, 42, 42, 42],
    "single": [300],
}

# Opt-in parity cases (short, so the committed binary stays small).
FULL_CASES = [
    "The river bank",
    "The savings bank",
    "O encosto do banco",
    "O gerente do banco",
    "The capital of France is",
    "Depositei dinheiro no",
    "def add(a, b):\n    return",
    "Tokenização divide o texto em tokens; tokenization splits text into",
    "The client walked to the bank today.",
    "The client walked to the bank yesterday.",
]


def environment():
    return {
        "python": platform.python_version(),
        "torch": torch.__version__,
        "transformers": transformers.__version__,
        "tokenizers": tokenizers.__version__,
        "revision": REVISION,
    }


def golden_tokens():
    tokenizer = AutoTokenizer.from_pretrained(MODEL)
    cases = [{"text": text, "ids": tokenizer(text, add_special_tokens=False)["input_ids"]} for text in TOKEN_CASES]
    write_json("golden-tokens.json", {"generator": "AutoTokenizer, add_special_tokens=False", **environment(), "cases": cases})


def tiny_checkpoint():
    torch.manual_seed(20261214)
    config = Qwen3Config(
        vocab_size=512,
        hidden_size=64,
        intermediate_size=128,
        num_hidden_layers=3,
        num_attention_heads=4,
        num_key_value_heads=2,
        head_dim=16,
        rope_theta=1000000.0,
        rms_norm_eps=1e-6,
        max_position_embeddings=128,
        tie_word_embeddings=True,
    )
    model = Qwen3ForCausalLM(config)
    # Larger random weights than the default initialization, so every layer changes the vectors visibly.
    with torch.no_grad():
        for name, parameter in model.named_parameters():
            if "norm" in name:
                parameter.copy_(1.0 + 0.1 * torch.randn_like(parameter))
            else:
                parameter.copy_(0.2 * torch.randn_like(parameter))
    model = model.to(torch.bfloat16)
    folder = os.path.join(OUT, "tiny-qwen3")
    model.save_pretrained(folder, safe_serialization=True)
    # The lab reads "torch_dtype" as the real checkpoint's config.json spells it.
    path = os.path.join(folder, "config.json")
    with open(path, encoding="utf-8") as stream:
        saved = json.load(stream)
    saved.pop("dtype", None)
    saved["torch_dtype"] = "bfloat16"
    with open(path, "w", encoding="utf-8") as stream:
        json.dump(saved, stream, indent=2, sort_keys=True)
        stream.write("\n")
    if os.path.exists(os.path.join(folder, "generation_config.json")):
        os.remove(os.path.join(folder, "generation_config.json"))

    # The reference runs the same BF16 weights widened to float32, as the lab does.
    reference = Qwen3ForCausalLM.from_pretrained(folder, torch_dtype=torch.float32, attn_implementation="eager").eval()
    sequences = {}
    with torch.no_grad():
        for name, ids in TINY_SEQUENCES.items():
            output = reference(torch.tensor([ids]), output_hidden_states=True)
            states = [output.hidden_states[s][0].tolist() for s in range(TINY_STATES)]
            sequences[name] = {"ids": ids, "states": states}
    write_json("tiny-reference.json", {**environment(), "states": TINY_STATES, "sequences": sequences})


def full_reference():
    tokenizer = AutoTokenizer.from_pretrained(MODEL)
    model = AutoModelForCausalLM.from_pretrained(MODEL, torch_dtype=torch.float32, attn_implementation="eager").eval()
    cases = []
    offset = 0
    with open(os.path.join(OUT, "full-reference.bin"), "wb") as binary:
        with torch.no_grad():
            for text in FULL_CASES:
                ids = tokenizer(text, add_special_tokens=False)["input_ids"]
                output = model(torch.tensor([ids]), output_hidden_states=True)
                for s in range(FULL_STATES):
                    values = output.hidden_states[s][0].flatten().tolist()
                    binary.write(struct.pack(f"<{len(values)}f", *values))
                cases.append({"text": text, "ids": ids, "offset": offset})
                offset += FULL_STATES * len(ids) * model.config.hidden_size
    write_json(
        "full-reference.json",
        {
            **environment(),
            "states": FULL_STATES,
            "hiddenSize": model.config.hidden_size,
            "layout": "for each case: states 0..8, each positions x hiddenSize, little-endian float32; offset in floats",
            "cases": cases,
        },
    )


def write_json(name, value):
    with open(os.path.join(OUT, name), "w", encoding="utf-8") as stream:
        json.dump(value, stream, ensure_ascii=False, indent=1)
        stream.write("\n")


if __name__ == "__main__":
    golden_tokens()
    tiny_checkpoint()
    full_reference()
    print("Fixtures written to", OUT)
