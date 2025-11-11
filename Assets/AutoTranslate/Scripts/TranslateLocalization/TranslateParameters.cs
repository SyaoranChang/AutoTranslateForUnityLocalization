using EqualchanceGames.Tools.GUIPro;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace EqualchanceGames.Tools.AutoTranslate
{
    public class TranslateParameters
    {
        private const string PREF_KEY_OVERRIDE = "AutoTranslate_CanOverrideWords";
        private const string PREF_KEY_EMPTY = "AutoTranslate_CanTranslateEmptyWords";
        private const string PREF_KEY_SMART = "AutoTranslate_CanTranslateSmartWords";

        public bool canOverrideWords = false;
        public bool canTranslateEmptyWords = false;
        public bool canTranslateSmartWords = true;
        public Dictionary<string, bool> IsTranslateStringTables = new Dictionary<string, bool>();

        public void FillDictinary(List<RowCheckList> rowCheckLists)
		{
            IsTranslateStringTables.Clear();
            foreach (RowCheckList rowCheckList in rowCheckLists)
			{
                IsTranslateStringTables.Add(rowCheckList.Name, rowCheckList.IsActive);
            }
		}

#if UNITY_EDITOR
        /// <summary>
        /// Load settings from EditorPrefs
        /// </summary>
        public void LoadPrefs()
        {
            canOverrideWords = EditorPrefs.GetBool(PREF_KEY_OVERRIDE, false);
            canTranslateEmptyWords = EditorPrefs.GetBool(PREF_KEY_EMPTY, false);
            canTranslateSmartWords = EditorPrefs.GetBool(PREF_KEY_SMART, true);
        }

        /// <summary>
        /// Save settings to EditorPrefs
        /// </summary>
        public void SavePrefs()
        {
            EditorPrefs.SetBool(PREF_KEY_OVERRIDE, canOverrideWords);
            EditorPrefs.SetBool(PREF_KEY_EMPTY, canTranslateEmptyWords);
            EditorPrefs.SetBool(PREF_KEY_SMART, canTranslateSmartWords);
        }
#endif
    }
}
