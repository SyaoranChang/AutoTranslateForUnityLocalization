using EqualchanceGames.Tools.Helpers;
using EqualchanceGames.Tools.InterfaceTranslate;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace EqualchanceGames.Tools.InterfaceTranslate
{
    public class GoogleApiFree : ITranslateApi
    {
        private const int MAXCHARS_FORREQUST = 5000;
        
        // Half-width bracket separators (original)
        private const String SEPARATE_STRING = " [𓀀] ";
        private const String SEPARATE_STRING2 = " [⨉] ";
        private const String SEPARATE_STRING3 = "[№]";
        private const String SEPARATE_STRING4 = "[⨉]";
        private const String SEPARATE_STRING5 = "[𓀀]";
        
        // Full-width bracket separators (for Japanese/Chinese translations)
        private const String SEPARATE_STRING_FW = " 【𓀀】 ";
        private const String SEPARATE_STRING2_FW = " 【⨉】 ";
        private const String SEPARATE_STRING3_FW = "【№】";
        private const String SEPARATE_STRING4_FW = "【⨉】";
        private const String SEPARATE_STRING5_FW = "【𓀀】";
        
        // Mixed bracket separators (half-width + full-width)
        private const String SEPARATE_STRING_MIX1 = " [𓀀】 ";
        private const String SEPARATE_STRING_MIX2 = " 【𓀀] ";
        private const String SEPARATE_STRING_MIX3 = " [⨉】 ";
        private const String SEPARATE_STRING_MIX4 = " 【⨉] ";
        private const String SEPARATE_STRING3_MIX = "[№】";

        private Dictionary<string, string> _ignoreLocale;
        
        /// <summary>
        /// Number of items to translate in each batch
        /// (Smaller batches are more reliable but slower)
        /// </summary>
        public int BatchSize = 10;
        
        /// <summary>
        /// Delay in milliseconds between translation batches to avoid rate limiting
        /// </summary>
        public int BatchDelayMs = 100;

        public GoogleApiFree() 
        {
            _ignoreLocale = new Dictionary<string, string>();
            //_ignoreLocale.Add("en-gb", "en-gb");
            //_ignoreLocale.Add("pt-pt", "pt-pt");
            //_ignoreLocale.Add("pt-br", "pt-br");
            _ignoreLocale.Add("zh-cn", "zh-cn");
            _ignoreLocale.Add("zh-tw", "zh-tw");
        }

		public bool CheckService()
		{
            return WebInformation.CheckService("https://translate.googleapis.com");
        }

        public string GetNameService()
        {
            return "GoogleApiFree";
        }

        public string MappingLocale(string namelocale)
        {
            namelocale = namelocale.ToLower();
            if ( namelocale.Contains("-") )
            {
                if (_ignoreLocale.ContainsKey(namelocale)) return _ignoreLocale[namelocale];
                int index = namelocale.IndexOf('-');
                return namelocale.Remove(index, namelocale.Length - index);
            }
            if (namelocale.Length > 2) throw new Exception("Locale Code invalide");
            return namelocale;
        }

        public string Translate(string sourceText, string sourceLanguage, string targetLanguage, string key = null)
        {
            string translationFromGoogle = RequestToGoogleApi(sourceText, sourceLanguage, targetLanguage, key);

            RespontTranslateGoogle respontTranslateGoogle = DeserializeRespont(translationFromGoogle);

            return respontTranslateGoogle.FullRespont;
        }

        public Dictionary<string, string> Translate(Dictionary<string, string> words, string sourceLanguage, string targetLanguage, string key = null)
        {
            Dictionary<string, string> targetWords = new Dictionary<string, string>();

            sourceLanguage = MappingLocale(sourceLanguage);
            targetLanguage = MappingLocale(targetLanguage);

            // Define separator array once for consistent splitting
            // Include both half-width and full-width brackets for Japanese/Chinese translations
            String[] separators = new String[15];
            separators[0] = SEPARATE_STRING;
            separators[1] = SEPARATE_STRING4;
            separators[2] = SEPARATE_STRING5;
            separators[3] = SEPARATE_STRING2;
            separators[4] = SEPARATE_STRING3;
            // Full-width bracket variants (used by Google Translate for Japanese/Chinese)
            separators[5] = SEPARATE_STRING_FW;
            separators[6] = SEPARATE_STRING2_FW;
            separators[7] = SEPARATE_STRING3_FW;
            separators[8] = SEPARATE_STRING4_FW;
            separators[9] = SEPARATE_STRING5_FW;
            // Mixed variants
            separators[10] = SEPARATE_STRING_MIX1;
            separators[11] = SEPARATE_STRING_MIX2;
            separators[12] = SEPARATE_STRING_MIX3;
            separators[13] = SEPARATE_STRING_MIX4;
            separators[14] = SEPARATE_STRING3_MIX;

            // Process in batches to avoid URL length limits
            var wordsList = words.ToList();
            int totalWords = wordsList.Count;
            int batchNumber = 0;

            //UnityEngine.Debug.Log($"[GoogleApiFree] Starting translation for {totalWords} words in batches of {BatchSize}");

            for (int i = 0; i < totalWords; i += BatchSize)
            {
                batchNumber++;
                int batchSize = System.Math.Min(BatchSize, totalWords - i);
                var currentBatch = wordsList.GetRange(i, batchSize);

                //UnityEngine.Debug.Log($"[GoogleApiFree] Batch {batchNumber}: Processing items {i + 1} to {i + batchSize} ({batchSize} items)");

                // Build request text
                StringBuilder batchText = new StringBuilder();
                foreach (var item in currentBatch)
                {
                    batchText.Append(item.Value);
                    batchText.Append(SEPARATE_STRING);
                }

                try
                {
                    // Send request
                    string requestText = batchText.ToString();
                    string translationFromGoogle = RequestToGoogleApi(requestText, sourceLanguage, targetLanguage, key);
                    RespontTranslateGoogle respontTranslateGoogle = DeserializeRespont(translationFromGoogle);
                    
                    // Split results - keep empty entries to maintain alignment
                    var rawSplitResult = respontTranslateGoogle.FullRespont.Split(separators, StringSplitOptions.None);
                    
                    // Clean up the split results: trim whitespace and filter meaningful entries
                    var splitResult = new List<string>();
                    foreach (var item in rawSplitResult)
                    {
                        string trimmed = item.Trim();
                        if (!string.IsNullOrWhiteSpace(trimmed))
                        {
                            splitResult.Add(trimmed);
                        }
                    }
                    
                    //UnityEngine.Debug.Log($"[GoogleApiFree] Batch {batchNumber}: Expected {batchSize} translations, received {splitResult.Count}");

                    // Validate result count
                    if (splitResult.Count != batchSize)
                    {
                        UnityEngine.Debug.LogWarning($"[GoogleApiFree] Batch {batchNumber}: Translation count mismatch! Expected {batchSize}, got {splitResult.Count}");
                        UnityEngine.Debug.LogWarning($"[GoogleApiFree] Request preview: {requestText.Substring(0, System.Math.Min(300, requestText.Length))}");
                        UnityEngine.Debug.LogWarning($"[GoogleApiFree] Response preview: {respontTranslateGoogle.FullRespont.Substring(0, System.Math.Min(500, respontTranslateGoogle.FullRespont.Length))}");
                        
                        // Debug: Show each split item
                        for (int debugIdx = 0; debugIdx < System.Math.Min(splitResult.Count, 15); debugIdx++)
                        {
                            UnityEngine.Debug.LogWarning($"[GoogleApiFree] Split[{debugIdx}]: '{splitResult[debugIdx]}'");
                        }
                    }

                    // Map results to dictionary
                    if (splitResult.Count == batchSize)
                    {
                        // Perfect match - direct mapping
                        for (int j = 0; j < currentBatch.Count; j++)
                        {
                            targetWords.Add(currentBatch[j].Key, splitResult[j]);
                        }
                    }
                    else
                    {
                        // Count mismatch - retry each item individually to avoid mapping errors
                        UnityEngine.Debug.LogWarning($"[GoogleApiFree] Translation count mismatch in batch {batchNumber}. Retrying items individually...");
                        
                        foreach (var item in currentBatch)
                        {
                            try
                            {
                                UnityEngine.Debug.Log($"[GoogleApiFree] Individually translating '{item.Key}': '{item.Value}'");
                                string singleTranslation = Translate(item.Value, sourceLanguage, targetLanguage, key);
                                UnityEngine.Debug.Log($"[GoogleApiFree] Individual result for '{item.Key}': '{singleTranslation}'");
                                targetWords.Add(item.Key, singleTranslation);
                                System.Threading.Thread.Sleep(BatchDelayMs / 2); // Shorter delay for individual items
                            }
                            catch (System.Exception ex)
                            {
                                UnityEngine.Debug.LogWarning($"[GoogleApiFree] Failed to translate '{item.Key}': {ex.Message}. Using original value.");
                                targetWords.Add(item.Key, item.Value);
                            }
                        }
                    }

                    // Add small delay between batches to avoid rate limiting
                    if (i + batchSize < totalWords)
                    {
                        System.Threading.Thread.Sleep(BatchDelayMs);
                    }
                }
                catch (System.Exception ex)
                {
                    UnityEngine.Debug.LogError($"[GoogleApiFree] Batch {batchNumber} failed with error: {ex.Message}");
                    // Use original values as fallback for this batch
                    foreach (var item in currentBatch)
                    {
                        if (!targetWords.ContainsKey(item.Key))
                        {
                            targetWords.Add(item.Key, item.Value);
                        }
                    }
                }
            }

            UnityEngine.Debug.Log($"[GoogleApiFree] Translation completed. Processed {targetWords.Count}/{totalWords} words");

            return targetWords;
        }

        public bool ValidateLocale(string namelocale)
        {
            namelocale = namelocale.ToLower();
            if ( namelocale.Contains("-") == true)
            {
                return _ignoreLocale.ContainsKey(namelocale);
            }
            return namelocale.Length < 3;
        }

        private RespontTranslateGoogle DeserializeRespont(string json)
        {
            RespontTranslateGoogle respontTranslateGoogle = new RespontTranslateGoogle();

            object respontObject = JsonConvert.DeserializeObject(json);
            JArray arrayGeneric = respontObject as JArray;
            JArray arrayWords = arrayGeneric.First() as JArray;
            StringBuilder fullrespont = new StringBuilder(MAXCHARS_FORREQUST);

            foreach (var arrayWord in arrayWords)
            {
                JArray array = arrayWord as JArray;
                JValue translatedWord = array[0] as JValue;
                JValue sourceWord = array[1] as JValue;
                respontTranslateGoogle.TargetWords.Add((string)translatedWord);
                respontTranslateGoogle.SourceWords.Add((string)sourceWord);

                fullrespont.Append(translatedWord);
            }
            respontTranslateGoogle.FullRespont = fullrespont.ToString();
            return respontTranslateGoogle;
        }

        private string RequestToGoogleApi(string sourceText, string sourceLanguage, string targetLanguage, string key = null)
        {
            string translationFromGoogle = "";

            // URL encode the source text to handle special characters properly
            string encodedSourceText = System.Uri.EscapeDataString(sourceText);

            string url = string.Empty;
            if ( key == null )
			{
                url = string.Format("https://translate.googleapis.com/translate_a/single?client=gtx&sl={0}&tl={1}&dt=t&q={2}",
                                                sourceLanguage,
                                                targetLanguage,
                                                encodedSourceText);
            }
            else
			{
                url = string.Format("https://translate.googleapis.com/translate_a/single?client=gtx&sl={0}&tl={1}&dt=t&q={2}&key={3}",
                                                sourceLanguage,
                                                targetLanguage,
                                                encodedSourceText,
                                                key);
            }

            using (WebClient wc = new WebClient())
            {
                wc.Headers.Add("user-agent", "Mozilla/5.0 (Windows NT 6.1) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/41.0.2228.0 Safari/537.36");
                wc.Encoding = System.Text.Encoding.UTF8;
                translationFromGoogle = wc.DownloadString(url);
            }

            return translationFromGoogle;
        }
    }

    public class RespontTranslateGoogle
    {
        public List<string> SourceWords = new List<string>();
        public List<string> TargetWords = new List<string>();
        public string FullRespont;
    }
}