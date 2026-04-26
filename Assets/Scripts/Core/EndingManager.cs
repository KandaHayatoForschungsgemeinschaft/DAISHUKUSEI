using System;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace DaiShukusei.Core
{
    // 結末判定を担う管理クラス
    // endings.json を起動時に読み込み、計器値・最終選択・殺傷記録から
    // 結末キーを決定する。閾値・選択肢の文字列はすべて JSON 由来とする
    public class EndingManager : MonoBehaviour
    {
        // ── 読込ファイル名（拡張子なし） ──
        [SerializeField] private string 結末ファイル名 = "endings";

        // ── 結末キー（必要に応じ Inspector から差替可能とする） ──
        [SerializeField] private string キー光明 = "甲";
        [SerializeField] private string キー闇従僕 = "乙";
        [SerializeField] private string キー散義 = "丙";

        // ── デバッグ判定用の仮入力（直書き回避のため SerializeField で外出し） ──
        [SerializeField] private string 既定デバッグ選択 = "証拠公開";

        // ── SterilityGauge 参照（Inspector 割当、未設定時は場面検索） ──
        [SerializeField] private SterilityGauge 計器参照;

        // ── endings.json から読み込んだ結末データ（JObject で保持） ──
        public JObject 結末データ { get; private set; }

        private void Awake()
        {
            結末読込();
        }

        private void Start()
        {
            // 計器参照が未設定なら場面から自動取得を試みる
            if (計器参照 == null)
            {
                計器参照 = FindObjectOfType<SterilityGauge>();
            }
        }

        // endings.json を読み込み JObject として保持する
        private void 結末読込()
        {
            string 内容 = JSON文字列取得(結末ファイル名);
            if (内容 == null) return;
            try
            {
                結末データ = JObject.Parse(内容);
            }
            catch (Exception 例外)
            {
                Debug.LogError("【EndingManager】結末JSONの解析に失敗：" + 例外.Message);
            }
        }

        // ── 公開メソッド：結末判定 ──
        // 評価順：殺傷記録 → 甲条件 → 乙
        public string 結末判定(int 計器値, string 最終選択, bool 殺傷記録)
        {
            if (結末データ == null)
            {
                Debug.LogError("【EndingManager】結末データが読み込まれていない");
                return null;
            }

            // 一. 殺傷記録があれば即座に丙
            if (殺傷記録)
            {
                return キー散義;
            }

            // 二. 甲の条件（必要計器値以上 かつ 必要選択一致）を評価
            JToken 甲 = 結末データ[キー光明];
            if (甲 != null)
            {
                int? 必要計器値 = (int?)甲["必要計器値"];
                string 必要選択 = (string)甲["必要選択"];
                bool 計器条件 = 必要計器値.HasValue && 計器値 >= 必要計器値.Value;
                bool 選択条件 = !string.IsNullOrEmpty(必要選択) && 最終選択 == 必要選択;
                if (計器条件 && 選択条件)
                {
                    return キー光明;
                }
            }

            // 三. いずれにも該当しなければ乙
            return キー闇従僕;
        }

        // ── 公開メソッド：結末キーから名称を取り出す ──
        public string 結末名称取得(string 結末キー)
        {
            if (結末データ == null)
            {
                Debug.LogError("【EndingManager】結末データが読み込まれていない");
                return null;
            }
            JToken 節 = 結末データ[結末キー];
            if (節 == null)
            {
                Debug.LogError("【EndingManager】未定義の結末キー：" + 結末キー);
                return null;
            }
            return (string)節["名称"];
        }

        // ── デバッグ用：現在の計器状態で結末を即時判定 ──
        public void デバッグ判定()
        {
            if (計器参照 == null)
            {
                計器参照 = FindObjectOfType<SterilityGauge>();
            }
            if (計器参照 == null)
            {
                Debug.LogError("【EndingManager】SterilityGauge が場面に存在しない");
                return;
            }

            int 計器値 = 計器参照.現在値取得();
            bool 殺傷記録 = 計器参照.殺傷記録確認();
            string 結末キー = 結末判定(計器値, 既定デバッグ選択, 殺傷記録);
            string 名称 = 結末名称取得(結末キー);

            Debug.Log($"【EndingManager】判定結果：キー={結末キー} 名称={名称} 計器値={計器値} 殺傷記録={殺傷記録} 最終選択={既定デバッグ選択}");
        }

        // ── JSON読込の共通処理 ──
        // 探索順：Resources → StreamingAssets/Data → Application.dataPath/Data
        private string JSON文字列取得(string ファイル名)
        {
            TextAsset 資源 = Resources.Load<TextAsset>(ファイル名);
            if (資源 != null) return 資源.text;

            string 経路1 = Path.Combine(Application.streamingAssetsPath, "Data", ファイル名 + ".json");
            if (File.Exists(経路1)) return File.ReadAllText(経路1);

            string 経路2 = Path.Combine(Application.dataPath, "Data", ファイル名 + ".json");
            if (File.Exists(経路2)) return File.ReadAllText(経路2);

            Debug.LogError("【EndingManager】JSONファイルが見つからない：" + ファイル名);
            return null;
        }
    }
}
