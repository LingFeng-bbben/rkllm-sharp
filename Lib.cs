using System.Runtime.InteropServices;
[assembly: System.Runtime.CompilerServices.DisableRuntimeMarshalling]
namespace rkllm_sharp
{

    public unsafe partial class _LLmInternal
    {
        [LibraryImport("librkllmrt.so")]
        protected static partial RKLLMParam rkllm_createDefaultParam();

        protected delegate void LLMResultCallback(RKLLMResult* result, IntPtr userdata, LLMCallState state);

        [LibraryImport("librkllmrt.so")]
        protected static partial int rkllm_init(out UIntPtr handle, RKLLMParam param, LLMResultCallback callback);

        [LibraryImport("librkllmrt.so")]
        protected static partial int rkllm_destroy(UIntPtr handle);

        [LibraryImport("librkllmrt.so")]
        protected static partial int rkllm_run(UIntPtr handle, RKLLMInput* rkllm_input, RKLLMInferParam* rkllm_infer_params, UIntPtr userdata);

        [LibraryImport("librkllmrt.so")]
        protected static partial int rkllm_abort(UIntPtr handle);

        [StructLayout(LayoutKind.Sequential)]
        protected struct RKLLMParam
        {
            public IntPtr model_path;         /**< Path to the model file. */
            public int max_context_len;        /**< Maximum number of tokens in the context window. */
            public int max_new_tokens;         /**< Maximum number of new tokens to generate. */
            public int top_k;                  /**< Top-K sampling parameter for token generation. */
            public float top_p;                    /**< Top-P (nucleus) sampling parameter. */
            public float temperature;              /**< Sampling temperature, affecting the randomness of token selection. */
            public float repeat_penalty;           /**< Penalty for repeating tokens in generation. */
            public float frequency_penalty;        /**< Penalizes frequent tokens during generation. */
            public float presence_penalty;         /**< Penalizes tokens based on their presence in the input. */
            public int mirostat;               /**< Mirostat sampling strategy flag (0 to disable). */
            public float mirostat_tau;             /**< Tau parameter for Mirostat sampling. */
            public float mirostat_eta;             /**< Eta parameter for Mirostat sampling. */
            [MarshalAs(UnmanagedType.I1)]
            public bool skip_special_token;        /**< Whether to skip special tokens during generation. */
            [MarshalAs(UnmanagedType.I1)]
            public bool is_async;                  /**< Whether to run inference asynchronously. */
            public IntPtr img_start;          /**< Starting position of an image in multimodal input. */
            public IntPtr img_end;            /**< Ending position of an image in multimodal input. */
            public IntPtr img_content;        /**< Pointer to the image content. */
            public RKLLMExtendParam extend_param; /**< Extend parameters. */
        };

        [StructLayout(LayoutKind.Explicit,Size =128)]
        protected struct RKLLMExtendParam
        {
            [FieldOffset(0)]
            public int base_domain_id;   /**< base_domain_id */
        }

        [StructLayout(LayoutKind.Sequential)]
        protected struct RKLLMResult
        {
            public IntPtr text;           /* Decoded text from the inference output. */
            public IntPtr tokens;              /* Array of Token structures, each containing a log probability and a token ID. */
            int num;                    /* Number of top tokens returned, typically those with the highest probabilities. */
        };

        protected enum LLMCallState
        {
            LLM_RUN_NORMAL = 0,         /* Inference status is normal and inference has not yet finished. */
            LLM_RUN_FINISH = 1,         /* Inference status is normal and inference has finished. */
            LLM_RUN_ERROR = 2           /* Inference status is abnormal. */
        };

        [StructLayout(LayoutKind.Explicit)]
        protected struct RKLLMInput
        {
            [FieldOffset(0)]
            public RKLLMInputType input_type; /**< Specifies the type of input provided (e.g., prompt, token, embed, multimodal). */

            [FieldOffset(4)]
            public IntPtr prompt_input;               /**< Text prompt input if input_type is RKLLM_INPUT_PROMPT. */
            //RKLLMEmbedInput embed_input;            /**< Embedding input if input_type is RKLLM_INPUT_EMBED. */
            //RKLLMTokenInput token_input;            /**< Token input if input_type is RKLLM_INPUT_TOKEN. */
            //RKLLMMultiModelInput multimodal_input;  /**< Multimodal input if input_type is RKLLM_INPUT_MULTIMODAL. */
        };

        protected enum RKLLMInputType
        {
            RKLLM_INPUT_PROMPT = 0, /**< Input is a text prompt. */
            RKLLM_INPUT_TOKEN = 1, /**< Input is a sequence of tokens. */
            RKLLM_INPUT_EMBED = 2, /**< Input is an embedding vector. */
            RKLLM_INPUT_MULTIMODAL = 3, /**< Input is multimodal (e.g., text and image). */
        }

        [StructLayout(LayoutKind.Sequential)]
        protected struct RKLLMInferParam
        {
            RKLLMInferMode mode = RKLLMInferMode.RKLLM_INFER_GENERATE;                    /**< Inference mode (e.g., generate or get last hidden layer). */
            RKLLMLoraParam* lora_params = null;            /**< Pointer to Lora adapter parameters. */
            RKLLMPromptCacheParam* prompt_cache_params = null; /**< Pointer to prompt cache parameters. */
            public RKLLMInferParam() { }
        }

        protected enum RKLLMInferMode
        {
            RKLLM_INFER_GENERATE = 0, /**< The LLM generates text based on input. */
            RKLLM_INFER_GET_LAST_HIDDEN_LAYER = 1, /**< The LLM retrieves the last hidden layer for further processing. */
        }

        [StructLayout(LayoutKind.Sequential)]
        protected struct RKLLMLoraParam
        {
            IntPtr lora_adapter_name; /**< Name of the Lora adapter. */
        }

        [StructLayout(LayoutKind.Sequential)]
        protected struct RKLLMPromptCacheParam
        {
            int save_prompt_cache;          /**< Flag to indicate whether to save the prompt cache (0 = don't save, 1 = save). */
            IntPtr prompt_cache_path;  /**< Path to the prompt cache file. */
        }
    }


    public class Rkllm : _LLmInternal, IDisposable
    {
        private UIntPtr _handle = 0;
        private RKLLMParam _internalParam;
        private IntPtr _ptrPath = IntPtr.Zero;
        private IntPtr _ptrPrompt = IntPtr.Zero;
        private string _lastMessages = "";
        private string _lastFinalMessage = "";
        private bool disposed = false;
        private AutoResetEvent _messageFinish;
        public bool isRunning;
        public delegate void OnModelMessageHandler(string msg, ModelState state);
        public delegate void OnModelMessageFinalHandler(string msg, ModelState state);
        public event OnModelMessageHandler? OnModelMessage;
        public event OnModelMessageFinalHandler? OnModelFinalMessage;
        public Rkllm(string modelPath, RkllmParameters p)
        {
            FileInfo modelfile = new FileInfo(modelPath);
            if (!modelfile.Exists) throw new FileNotFoundException("Model file not found.");
            _ptrPath = Marshal.StringToHGlobalAnsi(modelfile.FullName);
            _internalParam.model_path = _ptrPath;
            _internalParam.max_context_len = p.MaxContextLength;
            _internalParam.max_new_tokens = p.MaxNewTokens;
            _internalParam.top_k = p.TopK;
            _internalParam.top_p = p.TopP;
            _internalParam.temperature = p.Temperature;
            _internalParam.repeat_penalty = p.RepeatPenalty;
            _internalParam.frequency_penalty = p.FrequencyPenalty;
            _internalParam.presence_penalty = p.PresencePenalty;
            _internalParam.mirostat = p.MiroStatus;
            _internalParam.mirostat_tau = p.MiroStatusTargetEntropy;
            _internalParam.mirostat_eta = p.MiroStatusLearningRate;
            _messageFinish = new AutoResetEvent(false);
            unsafe
            {
                var ret = rkllm_init(out _handle, _internalParam, callback);
                if (ret != 0)
                {
                    throw new Exception("RKllm init ERROR!!");
                }
            }
        }
        private unsafe void callback(RKLLMResult* _result, IntPtr userdata, LLMCallState _state)
        {
            ModelState state = (ModelState)(int)_state;
            if (state == ModelState.LLM_RUN_NORMAL)
            {
                isRunning = true;
                var str = Marshal.PtrToStringAnsi(_result->text);
                if (str == null) str = "";
                _lastMessages += str;
                if (OnModelMessage != null)
                    OnModelMessage(str, state);
            }
            if (state == ModelState.LLM_RUN_FINISH)
            {
                isRunning = false;
                if (OnModelFinalMessage != null)
                    OnModelFinalMessage(_lastMessages, state);

                _lastFinalMessage = _lastMessages;
                _messageFinish.Set();
                _lastMessages = "";
            }
            if (state == ModelState.LLM_RUN_ERROR)
            {
                isRunning = false;
                this.Dispose();
                throw new Exception("Text Genaration Error");
            }
        }

        public void Trigger(string prompt)
        {
            if (isRunning)
                throw new Exception("Cannot fire new prompt while the model is running!");
            if (_ptrPrompt != IntPtr.Zero)
                Marshal.FreeHGlobal(_ptrPrompt);
            _ptrPrompt = Marshal.StringToHGlobalAnsi(prompt);
            int ret = 0;
            unsafe
            {
                var input = new RKLLMInput()
                {
                    input_type = RKLLMInputType.RKLLM_INPUT_PROMPT,
                    prompt_input = _ptrPrompt
                };
                var param = new RKLLMInferParam();
                ret = rkllm_run(_handle, &input, &param, UIntPtr.Zero);
            }
            if (ret != 0)
            {
                throw new Exception("RKLLM run Error");
            }
        }

        public async Task<string> RunAsync(string prompt)
        {
            if (isRunning)
                throw new Exception("Cannot fire new prompt while the model is running!");
            if (_ptrPrompt != IntPtr.Zero)
                Marshal.FreeHGlobal(_ptrPrompt);

            _ptrPrompt = Marshal.StringToHGlobalAnsi(prompt);
            int ret = 0;
            unsafe
            {
                var input = new RKLLMInput()
                {
                    input_type = RKLLMInputType.RKLLM_INPUT_PROMPT,
                    prompt_input = _ptrPrompt
                };
                var param = new RKLLMInferParam();
                ret = rkllm_run(_handle, &input, &param, UIntPtr.Zero);
            }
            if (ret != 0)
            {
                throw new Exception("RKLLM run Error");
            }
            await Task.Run(() => _messageFinish.WaitOne());
            var predict = _lastFinalMessage;

            return predict;
        }

        public void Abort()
        {
            isRunning = false;
            if (_ptrPrompt != IntPtr.Zero)
                Marshal.FreeHGlobal(_ptrPrompt);
            rkllm_abort(_handle);
        }
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!this.disposed)
            {

                if (disposing)
                {
                    //other managed
                }
                rkllm_destroy(_handle);
                Marshal.FreeHGlobal(_ptrPath);
                Marshal.FreeHGlobal(_ptrPrompt);
                _handle = UIntPtr.Zero;

                // Note disposing has been done.
                disposed = true;
            }
        }

        ~Rkllm()
        {
            Dispose(disposing: false);
        }
        public enum ModelState
        {
            LLM_RUN_NORMAL = 0,         /* Inference status is normal and inference has not yet finished. */
            LLM_RUN_FINISH = 1,         /* Inference status is normal and inference has finished. */
            LLM_RUN_ERROR = 2           /* Inference status is abnormal. */
        };
    }

    public class RkllmParameters
    {
        public int MaxContextLength = 512;    /* Maximum size of the context. */
        public int MaxNewTokens = -1;     /* Maximum number of tokens to generate during model inference. */
        public int TopK = 40;              /* The number of highest probability tokens to consider for generation. */
        public float TopP = 0.9f;                /* Nucleus sampling: cumulative probability cutoff to use for token selection. */
        public float Temperature = 0.8f;          /* Hyperparameter to control the randomness of predictions by scaling the logits before applying softmax. */
        public float RepeatPenalty = 1.1f;       /* Penalty applied to the logits of previously generated tokens, helps prevent repetitive or monotonic text. */
        public float FrequencyPenalty = 0;    /* Penalty for repeating the same word or phrase, reducing the likelihood of repeated content. */
        public float PresencePenalty = 0;     /* Penalty or reward for introducing new tokens into the generated text. */
        public int MiroStatus = 0;           /* Enables mirostat algorithm, where 0 = off, 1 = use mirostat algorithm, 2 = use mirostat 2.0 algorithm. */
        public float MiroStatusTargetEntropy = 5;         /* Target entropy (perplexity) for mirostat algorithm, setting the desired complexity of the generated text. */
        public float MiroStatusLearningRate = 0.1f;         /* Learning rate for the mirostat algorithm. */
    }
}