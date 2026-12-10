## This is a C# wrapper for [rkllm-runtime](https://github.com/airockchip/rknn-llm)

With this wrapper you can run converted large language models on the Rockchip NPU (RK3588 / RK3576 / RK3562) from .NET.

You need to convert your model to `.rkllm` first, and you need the matching `librkllmrt.so`.

- Models / runtimes: <https://github.com/airockchip/rknn-llm/releases>
- NPU driver >= v0.9.8, check with `sudo cat /sys/kernel/debug/rknpu/version`

## Version compatibility

This branch targets **rknn-llm `release-v1.3.x`** (tested with v1.3.1 + rknpu driver 0.9.8 on RK3588).

The 1.3.x C API differs from 1.1.x in ways that silently corrupt memory if you keep the old layouts, so the
wrapper was re-ported against the new header:

| item | 1.1.x | 1.3.x |
| :--- | :--- | :--- |
| `rkllm_init` | `(LLMHandle*, RKLLMParam by value, callback fn)` | `(LLMHandle*, RKLLMParam*, RKLLMCallback*)` |
| `LLMCallState` | `NORMAL=0, WAITING=1, FINISH=2, ERROR=3` | same values, callback now returns `int` |
| `RKLLMParam` | 168 bytes | 184 bytes (`n_keep`, `ignore_eos_token`, new `extend_param`) |
| `RKLLMInput` | flat | `role`, `enable_thinking`, `input_type`, union @16 (208 bytes) |
| `RKLLMInferParam` | 3 fields | adds `sampling_params`, `keep_history`, `max_new_tokens` |
| `RKLLMResult` | `text, tokens, num` | `text, token_id, last_hidden_layer, logits, perf` |

All struct layouts in `Lib.cs` are `LayoutKind.Explicit` and were verified against the 1.3.1 header with
`sizeof()` / `offsetof()`, so a header change shows up as a compile-time-visible constant to fix.

If you are still on rknn-llm 1.1.x, use the `master` branch / `1.x` package instead.

## Sample

````C#
using rkllm_sharp;

var llm = new Rkllm("/home/orangepi/models/DeepSeek-R1-Distill-Qwen-1.5B_W8A8_RK3588.rkllm",
                     new RkllmParameters {
                         MaxContextLength = 4096,
                         MaxNewTokens = 512,
                         Temperature = 0.6f,
                         TopK = 1,
                         EnableThinking = true,   // Qwen3 & co.
                         KeepHistory = 0,         // 1 = multi-turn, keep the KV cache
                     });

// streaming
llm.OnModelMessage += (string msg, Rkllm.ModelState state) => Console.Write(msg);

string answer = await llm.RunAsync("用一句话解释什么是量子纠缠。");
Console.WriteLine();
Console.WriteLine($"perf: {llm.LastPerf}");   // prefill/generate timings, peak memory
llm.Dispose();
````

`Trigger(prompt)` is the blocking variant, `Abort()` stops a running inference and
`ClearKvCache()` drops the conversation history.

## Notes

- `RunAsync` starts the inference on a worker thread, so `OnModelMessage` streams token by token.
- `LLM_RUN_WAITING` (a character split across two callbacks) is decoded through a stateful UTF-8 decoder,
  so multi-byte characters are never emitted half-broken.
- The runtime reports `RkllmPerf` at the end of every inference (`Tok/s`, peak memory).
