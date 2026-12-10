using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

[assembly: System.Runtime.CompilerServices.DisableRuntimeMarshalling]
namespace rkllm_sharp
{
    /// <summary>
    /// Thin P/Invoke layer for librkllmrt.so, ported to the RKLLM 1.3.x C API.
    /// Struct layouts are explicit and match
    /// rkllm-runtime/Linux/librkllm_api/include/rkllm.h (release-v1.3.1) byte for byte.
    /// </summary>
    public unsafe partial class _LLmInternal
    {
        private const string LIB = "librkllmrt.so";

        [LibraryImport(LIB)]
        protected static partial RKLLMParam rkllm_createDefaultParam();

        [LibraryImport(LIB)]
        protected static partial int rkllm_init(out IntPtr handle, ref RKLLMParam param, ref RKLLMCallback callback);

        [LibraryImport(LIB)]
        protected static partial int rkllm_destroy(IntPtr handle);

        [LibraryImport(LIB)]
        protected static partial int rkllm_run(IntPtr handle, RKLLMInput* rkllm_input, RKLLMInferParam* rkllm_infer_params, IntPtr userdata);

        [LibraryImport(LIB)]
        protected static partial int rkllm_abort(IntPtr handle);

        [LibraryImport(LIB)]
        protected static partial int rkllm_clear_kv_cache(IntPtr handle, int keep_system_prompt, int* start_pos, int* end_pos);

        [LibraryImport(LIB)]
        protected static partial int rkllm_is_running(IntPtr handle);

        // ------------------------------------------------------------------ structs
        // Offsets below were verified against the 1.3.1 header with offsetof()/sizeof():
        //   RKLLMExtendParam 120  RKLLMParam 184  RKLLMInput 208
        //   RKLLMInferParam   40  RKLLMResult 72  RKLLMCallback 48

        [StructLayout(LayoutKind.Explicit, Size = 120)]
        protected struct RKLLMExtendParam
        {
            [FieldOffset(0)] public int base_domain_id;
            [FieldOffset(4)] public byte embed_flash;
            [FieldOffset(5)] public sbyte enabled_cpus_num;
            [FieldOffset(8)] public uint enabled_cpus_mask;
            [FieldOffset(12)] public byte n_batch;
            [FieldOffset(13)] public sbyte use_cross_attn;
        }

        [StructLayout(LayoutKind.Explicit, Size = 184)]
        protected struct RKLLMParam
        {
            [FieldOffset(0)] public IntPtr model_path;
            [FieldOffset(8)] public int max_context_len;
            [FieldOffset(12)] public int max_new_tokens;
            [FieldOffset(16)] public int top_k;
            [FieldOffset(20)] public int n_keep;
            [FieldOffset(24)] public float top_p;
            [FieldOffset(28)] public float temperature;
            [FieldOffset(32)] public float repeat_penalty;
            [FieldOffset(36)] public float frequency_penalty;
            [FieldOffset(40)] public float presence_penalty;
            [FieldOffset(44)] public int mirostat;
            [FieldOffset(48)] public float mirostat_tau;
            [FieldOffset(52)] public float mirostat_eta;
            [FieldOffset(56)] public byte skip_special_token;
            [FieldOffset(57)] public byte ignore_eos_token;
            [FieldOffset(58)] public byte is_async;
            [FieldOffset(60)] public RKLLMExtendParam extend_param;
        }

        [StructLayout(LayoutKind.Explicit, Size = 48)]
        protected struct RKLLMCallback
        {
            [FieldOffset(0)] public IntPtr result_callback;
            [FieldOffset(8)] public IntPtr result_userdata;
            [FieldOffset(16)] public IntPtr tokenizer_callback;
            [FieldOffset(24)] public IntPtr tokenizer_userdata;
            [FieldOffset(32)] public IntPtr embed_callback;
            [FieldOffset(40)] public IntPtr embed_userdata;
        }

        [StructLayout(LayoutKind.Explicit, Size = 208)]
        protected struct RKLLMInput
        {
            [FieldOffset(0)] public IntPtr role;
            [FieldOffset(8)] public byte enable_thinking;
            [FieldOffset(12)] public int input_type;
            [FieldOffset(16)] public IntPtr prompt_input;
        }

        [StructLayout(LayoutKind.Explicit, Size = 40)]
        protected struct RKLLMInferParam
        {
            [FieldOffset(0)] public int mode;
            [FieldOffset(8)] public IntPtr lora_params;
            [FieldOffset(16)] public IntPtr prompt_cache_params;
            [FieldOffset(24)] public IntPtr sampling_params;
            [FieldOffset(32)] public int keep_history;
            [FieldOffset(36)] public int max_new_tokens;
        }

        [StructLayout(LayoutKind.Explicit, Size = 72)]
        protected struct RKLLMResult
        {
            [FieldOffset(0)] public IntPtr text;
            [FieldOffset(8)] public int token_id;
            /* RKLLMResultLastHiddenLayer */
            [FieldOffset(16)] public IntPtr hidden_states;
            [FieldOffset(24)] public int embd_size;
            [FieldOffset(28)] public int hidden_num_tokens;
            /* RKLLMResultLogits */
            [FieldOffset(32)] public IntPtr logits;
            [FieldOffset(40)] public int vocab_size;
            [FieldOffset(44)] public int logits_num_tokens;
            /* RKLLMPerfStat */
            [FieldOffset(48)] public float prefill_time_ms;
            [FieldOffset(52)] public int prefill_tokens;
            [FieldOffset(56)] public float generate_time_ms;
            [FieldOffset(60)] public int generate_tokens;
            [FieldOffset(64)] public float memory_usage_mb;
        }

        protected enum RKLLMInputType
        {
            RKLLM_INPUT_PROMPT = 0,
            RKLLM_INPUT_TOKEN = 1,
            RKLLM_INPUT_EMBED = 2,
            RKLLM_INPUT_MULTIMODAL = 3,
        }

        protected enum RKLLMInferMode
        {
            RKLLM_INFER_GENERATE = 0,
            RKLLM_INFER_GET_LAST_HIDDEN_LAYER = 1,
            RKLLM_INFER_GET_LOGITS = 2,
        }
    }


    /// <summary>Performance counters reported by the runtime at the end of an inference.</summary>
    public readonly struct RkllmPerf
    {
        public readonly float PrefillTimeMs;
        public readonly int PrefillTokens;
        public readonly float GenerateTimeMs;
        public readonly int GenerateTokens;
        public readonly float MemoryUsageMb;

        public RkllmPerf(float prefillTimeMs, int prefillTokens, float generateTimeMs, int generateTokens, float memoryUsageMb)
        {
            PrefillTimeMs = prefillTimeMs;
            PrefillTokens = prefillTokens;
            GenerateTimeMs = generateTimeMs;
            GenerateTokens = generateTokens;
            MemoryUsageMb = memoryUsageMb;
        }

        public double PrefillTokensPerSecond => PrefillTimeMs > 0 ? PrefillTokens * 1000.0 / PrefillTimeMs : 0;
        public double GenerateTokensPerSecond => GenerateTimeMs > 0 ? GenerateTokens * 1000.0 / GenerateTimeMs : 0;

        public override string ToString() =>
            $"prefill {PrefillTokens} tok / {PrefillTimeMs:F1} ms ({PrefillTokensPerSecond:F2} tok/s), " +
            $"generate {GenerateTokens} tok / {GenerateTimeMs:F1} ms ({GenerateTokensPerSecond:F2} tok/s), " +
            $"mem {MemoryUsageMb:F0} MB";
    }

    public class Rkllm : _LLmInternal, IDisposable
    {
        /// <summary>Inference state reported by the runtime (values match LLMCallState in 1.3.x).</summary>
        public enum ModelState
        {
            LLM_RUN_NORMAL = 0,   /* token(s) decoded, inference continues */
            LLM_RUN_WAITING = 1,  /* trailing bytes form an incomplete UTF-8 character */
            LLM_RUN_FINISH = 2,   /* inference finished */
            LLM_RUN_ERROR = 3     /* inference failed */
        }

        private IntPtr _handle = IntPtr.Zero;
        private IntPtr _ptrPath = IntPtr.Zero;
        private IntPtr _ptrRole = IntPtr.Zero;
        private GCHandle _selfHandle;

        private readonly RKLLMInputType _inputType = RKLLMInputType.RKLLM_INPUT_PROMPT;
        private readonly byte _enableThinking;
        private readonly int _keepHistory;

        private readonly AutoResetEvent _messageFinish = new(false);
        private readonly Decoder _utf8 = Encoding.UTF8.GetDecoder();
        private readonly object _gate = new();

        private string _lastMessages = "";
        private string _lastFinalMessage = "";
        private string? _runError;
        private volatile bool _isRunning;
        private bool _disposed;

        public bool IsRunning => _isRunning;
        public RkllmPerf? LastPerf { get; private set; }

        public delegate void OnModelMessageHandler(string msg, ModelState state);
        public delegate void OnModelMessageFinalHandler(string msg, ModelState state);
        public event OnModelMessageHandler? OnModelMessage;
        public event OnModelMessageFinalHandler? OnModelFinalMessage;

        public unsafe Rkllm(string modelPath, RkllmParameters p)
        {
            FileInfo modelfile = new FileInfo(modelPath);
            if (!modelfile.Exists) throw new FileNotFoundException("Model file not found.", modelPath);

            _ptrPath = Marshal.StringToHGlobalAnsi(modelfile.FullName);
            _ptrRole = Marshal.StringToHGlobalAnsi("user");
            _enableThinking = (byte)(p.EnableThinking ? 1 : 0);
            _keepHistory = p.KeepHistory;
            _selfHandle = GCHandle.Alloc(this);

            var callback = new RKLLMCallback
            {
                result_callback = (IntPtr)(delegate* unmanaged[Cdecl]<IntPtr, IntPtr, int, int>)&OnResultStatic,
                result_userdata = GCHandle.ToIntPtr(_selfHandle),
            };

            // Start from the runtime's own defaults (n_keep, CPU affinity, ...), then override.
            var param = rkllm_createDefaultParam();
            param.model_path = _ptrPath;
            param.max_context_len = p.MaxContextLength;
            param.max_new_tokens = p.MaxNewTokens;
            param.top_k = p.TopK;
            param.top_p = p.TopP;
            param.temperature = p.Temperature;
            param.repeat_penalty = p.RepeatPenalty;
            param.frequency_penalty = p.FrequencyPenalty;
            param.presence_penalty = p.PresencePenalty;
            param.mirostat = p.MiroStatus;
            param.mirostat_tau = p.MiroStatusTargetEntropy;
            param.mirostat_eta = p.MiroStatusLearningRate;
            param.skip_special_token = (byte)(p.SkipSpecialToken ? 1 : 0);
            param.ignore_eos_token = (byte)(p.IgnoreEosToken ? 1 : 0);
            param.is_async = 0;
            param.extend_param.embed_flash = (byte)(p.EmbedFlash ? 1 : 0);
            if (p.EnabledCpuCount > 0)
            {
                param.extend_param.enabled_cpus_num = (sbyte)p.EnabledCpuCount;
                param.extend_param.enabled_cpus_mask = p.EnabledCpuMask;
            }

            int ret = rkllm_init(out _handle, ref param, ref callback);
            if (ret != 0)
            {
                if (_handle != IntPtr.Zero) rkllm_destroy(_handle);
                _handle = IntPtr.Zero;
                _selfHandle.Free();
                throw new Exception($"rkllm_init failed (ret={ret}); check the model file and max_context_len/max_new_tokens.");
            }
        }

        // --------------------------------------------------------------- callback

        /// <summary>Native entry point. Must never let an exception escape into the C++ frame.</summary>
        [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvCdecl) })]
        private static int OnResultStatic(IntPtr resultPtr, IntPtr userdata, int state)
        {
            try
            {
                var self = (Rkllm)GCHandle.FromIntPtr(userdata).Target!;
                return self.OnResult(resultPtr, state);
            }
            catch
            {
                return 0;
            }
        }

        private int OnResult(IntPtr resultPtr, int state)
        {
            try
            {
                switch ((ModelState)state)
                {
                    case ModelState.LLM_RUN_NORMAL:
                    case ModelState.LLM_RUN_WAITING:
                        Emit(resultPtr);
                        break;

                    case ModelState.LLM_RUN_FINISH:
                        Emit(resultPtr);
                        CapturePerf(resultPtr);
                        _isRunning = false;
                        _lastFinalMessage = _lastMessages;
                        _lastMessages = "";
                        OnModelFinalMessage?.Invoke(_lastFinalMessage, ModelState.LLM_RUN_FINISH);
                        _messageFinish.Set();
                        break;

                    case ModelState.LLM_RUN_ERROR:
                        _isRunning = false;
                        _runError = "rkllm inference error";
                        _messageFinish.Set();
                        break;
                }
            }
            catch (Exception ex)
            {
                _runError = ex.Message;
                _isRunning = false;
                _messageFinish.Set();
            }
            return 0;
        }

        /// <summary>Decode the text of one callback through a stateful UTF-8 decoder, so a character
        /// split across two callbacks (LLM_RUN_WAITING) is never emitted half-broken.</summary>
        private unsafe void Emit(IntPtr resultPtr)
        {
            if (resultPtr == IntPtr.Zero) return;
            IntPtr text = ((RKLLMResult*)resultPtr)->text;
            if (text == IntPtr.Zero) return;
            byte* p = (byte*)text;
            int len = 0;
            while (p[len] != 0) len++;
            if (len == 0) return;

            int charCount = _utf8.GetCharCount(p, len, flush: false);
            if (charCount <= 0) return;
            char[] buffer = new char[charCount];
            int written;
            fixed (char* cp = buffer)
            {
                written = _utf8.GetChars(p, len, cp, charCount, flush: false);
            }
            if (written <= 0) return;

            var chunk = new string(buffer, 0, written);
            _lastMessages += chunk;
            OnModelMessage?.Invoke(chunk, ModelState.LLM_RUN_NORMAL);
        }

        private unsafe void CapturePerf(IntPtr resultPtr)
        {
            if (resultPtr == IntPtr.Zero) return;
            RKLLMResult* r = (RKLLMResult*)resultPtr;
            LastPerf = new RkllmPerf(r->prefill_time_ms, r->prefill_tokens, r->generate_time_ms, r->generate_tokens, r->memory_usage_mb);
        }

        // -------------------------------------------------------------- inference

        private void ThrowIfBusy()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(Rkllm));
            if (_isRunning) throw new Exception("Cannot fire new prompt while the model is running!");
        }

        private unsafe int RunNative(IntPtr promptPtr, int maxNewTokens)
        {
            var input = new RKLLMInput
            {
                role = _ptrRole,
                enable_thinking = _enableThinking,
                input_type = (int)_inputType,
                prompt_input = promptPtr,
            };
            var infer = new RKLLMInferParam
            {
                mode = (int)RKLLMInferMode.RKLLM_INFER_GENERATE,
                keep_history = _keepHistory,
                max_new_tokens = maxNewTokens,
            };
            return rkllm_run(_handle, &input, &infer, IntPtr.Zero);
        }

        private void ResetState()
        {
            lock (_gate)
            {
                _lastMessages = "";
                _runError = null;
                LastPerf = null;
                _utf8.Reset();
                _messageFinish.Reset();
                _isRunning = true;
            }
        }

        private string FinishRun()
        {
            _messageFinish.WaitOne();
            if (_runError != null) throw new Exception(_runError);
            return _lastFinalMessage;
        }

        /// <summary>Run one inference synchronously (blocks until the model is done).</summary>
        public void Trigger(string prompt)
        {
            ThrowIfBusy();
            ResetState();
            IntPtr promptPtr = Marshal.StringToHGlobalAnsi(prompt);
            try
            {
                int ret = RunNative(promptPtr, 0);
                if (ret != 0)
                {
                    _isRunning = false;
                    throw new Exception($"rkllm_run failed (ret={ret})");
                }
                FinishRun();
            }
            finally
            {
                Marshal.FreeHGlobal(promptPtr);
            }
        }

        /// <summary>Run one inference without blocking the caller; streams via OnModelMessage.</summary>
        public async Task<string> RunAsync(string prompt)
        {
            ThrowIfBusy();
            ResetState();
            IntPtr promptPtr = Marshal.StringToHGlobalAnsi(prompt);
            try
            {
                int ret = await Task.Run(() => RunNative(promptPtr, 0)).ConfigureAwait(false);
                if (ret != 0)
                {
                    _isRunning = false;
                    throw new Exception($"rkllm_run failed (ret={ret})");
                }
                return await Task.Run(FinishRun).ConfigureAwait(false);
            }
            finally
            {
                Marshal.FreeHGlobal(promptPtr);
            }
        }

        /// <summary>Ask the runtime to stop the running inference.</summary>
        public void Abort()
        {
            if (_handle != IntPtr.Zero) rkllm_abort(_handle);
            _isRunning = false;
        }

        /// <summary>Clear the KV cache (and drop the conversation history).</summary>
        public unsafe void ClearKvCache(int keepSystemPrompt = 0)
        {
            if (_handle == IntPtr.Zero) return;
            unsafe { rkllm_clear_kv_cache(_handle, keepSystemPrompt, null, null); }
            _utf8.Reset();
            _lastMessages = "";
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;
            _isRunning = false;
            if (_handle != IntPtr.Zero)
            {
                rkllm_destroy(_handle);
                _handle = IntPtr.Zero;
            }
            if (_ptrPath != IntPtr.Zero) { Marshal.FreeHGlobal(_ptrPath); _ptrPath = IntPtr.Zero; }
            if (_ptrRole != IntPtr.Zero) { Marshal.FreeHGlobal(_ptrRole); _ptrRole = IntPtr.Zero; }
            if (_selfHandle.IsAllocated) _selfHandle.Free();
            _messageFinish.Dispose();
            _disposed = true;
        }

        ~Rkllm()
        {
            Dispose(false);
        }
    }

    public class RkllmParameters
    {
        public int MaxContextLength = 4096;    /* Maximum size of the context. */
        public int MaxNewTokens = 512;         /* Maximum number of tokens to generate during model inference. */
        public int TopK = 1;                   /* The number of highest probability tokens to consider for generation. */
        public float TopP = 0.9f;              /* Nucleus sampling: cumulative probability cutoff to use for token selection. */
        public float Temperature = 0.8f;       /* Hyperparameter to control the randomness of predictions by scaling the logits before applying softmax. */
        public float RepeatPenalty = 1.1f;     /* Penalty applied to the logits of previously generated tokens. */
        public float FrequencyPenalty = 0;     /* Penalty for repeating the same word or phrase. */
        public float PresencePenalty = 0;      /* Penalty or reward for introducing new tokens into the generated text. */
        public int MiroStatus = 0;             /* Enables mirostat algorithm: 0 = off, 1 = mirostat, 2 = mirostat 2.0. */
        public float MiroStatusTargetEntropy = 5;
        public float MiroStatusLearningRate = 0.1f;

        /* --- rkllm 1.3.x additions --- */
        public bool SkipSpecialToken = true;   /* Strip <|im_end|> and friends from the output. */
        public bool IgnoreEosToken = false;    /* Keep generating even after EOS (rarely wanted). */
        public bool EmbedFlash = true;         /* Stream the embedding table from flash to save RAM. */
        public bool EnableThinking = true;     /* Qwen3 & co.: allow the model to emit a reasoning block. */
        public int KeepHistory = 0;            /* 1 = keep the KV cache between runs (multi-turn), 0 = single-turn. */
        public int EnabledCpuCount = 0;        /* 0 = library default (4 cores on RK3588). */
        public uint EnabledCpuMask = 0;        /* Bitmask of CPUs; 0 = library default. */
    }
}
