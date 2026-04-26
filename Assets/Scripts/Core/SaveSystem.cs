using System;
using System.IO;
using UnityEngine;

namespace DaiShukusei.Core
{
    // 保存対象の項目を定義するクラス
    // JsonUtility でシリアライズするため [Serializable] を付与し、
    // 各フィールドは public とする。初期値はフィールド初期化子で表現する
    [Serializable]
    public class SaveData
    {
        public int 現在章番号 = 1;
        public int 計器値 = 0;
        public bool 殺傷記録 = false;
        public string 最終選択 = string.Empty;
        public string 難易度 = string.Empty;
    }

    // セーブデータの永続化を担う管理クラス
    // System.IO.File と JsonUtility を用いて persistentDataPath に保存する
    public class SaveSystem : MonoBehaviour
    {
        // ── 保存ファイル名（拡張子込み、Inspector から差替可能） ──
        [SerializeField] private string 保存ファイル名 = "save.json";

        // ── リセット時に戻す章番号（直書き回避のため SerializeField） ──
        [SerializeField] private int 初期章番号 = 1;

        // ── 関連参照（Inspector 割当、未設定時は場面検索） ──
        [SerializeField] private SterilityGauge 計器参照;

        // 保存先の絶対パスを動的に算出する（persistentDataPath は実行時に確定）
        private string 保存経路 => Path.Combine(Application.persistentDataPath, 保存ファイル名);

        private void Start()
        {
            // 参照が未設定なら場面から自動取得を試みる
            if (計器参照 == null)
            {
                計器参照 = FindObjectOfType<SterilityGauge>();
            }
        }

        // ── 公開メソッド：保存 ──
        // SterilityGauge と GameManager から現在値を集め JSON で書き出す
        public void 保存()
        {
            if (計器参照 == null)
            {
                計器参照 = FindObjectOfType<SterilityGauge>();
            }

            SaveData データ = new SaveData();

            // 計器値・殺傷記録は SterilityGauge から取得
            if (計器参照 != null)
            {
                データ.計器値 = 計器参照.現在値取得();
                データ.殺傷記録 = 計器参照.殺傷記録確認();
            }
            else
            {
                Debug.LogWarning("【SaveSystem】SterilityGauge が見つからない。計器値は既定値で保存する");
            }

            // 章番号・難易度は GameManager から取得
            if (GameManager.実例 != null)
            {
                データ.現在章番号 = GameManager.実例.現在章番号;
                データ.難易度 = GameManager.実例.現在難易度 ?? string.Empty;
            }
            else
            {
                Debug.LogWarning("【SaveSystem】GameManager の実例が見つからない。章番号・難易度は既定値で保存する");
            }

            try
            {
                string json = JsonUtility.ToJson(データ, true);
                File.WriteAllText(保存経路, json);
                Debug.Log("【SaveSystem】保存完了：" + 保存経路);
            }
            catch (Exception 例外)
            {
                Debug.LogError("【SaveSystem】保存に失敗：" + 例外.Message);
            }
        }

        // ── 公開メソッド：読込 ──
        // 保存ファイルが無い場合や解析に失敗した場合は初期値の SaveData を返す
        public SaveData 読込()
        {
            if (!File.Exists(保存経路))
            {
                return new SaveData();
            }

            try
            {
                string json = File.ReadAllText(保存経路);
                SaveData データ = JsonUtility.FromJson<SaveData>(json);
                if (データ == null)
                {
                    Debug.LogWarning("【SaveSystem】セーブデータの解析結果が空のため初期値を返す");
                    return new SaveData();
                }
                return データ;
            }
            catch (Exception 例外)
            {
                Debug.LogWarning("【SaveSystem】セーブデータの読込に失敗：" + 例外.Message);
                return new SaveData();
            }
        }

        // ── 公開メソッド：リセット ──
        // セーブファイル削除・計器初期化・章番号リセットを一括で行う
        public void リセット()
        {
            try
            {
                if (File.Exists(保存経路))
                {
                    File.Delete(保存経路);
                }
            }
            catch (Exception 例外)
            {
                Debug.LogWarning("【SaveSystem】セーブデータの削除に失敗：" + 例外.Message);
            }

            // 計器の状態を初期値へ戻す
            if (計器参照 == null)
            {
                計器参照 = FindObjectOfType<SterilityGauge>();
            }
            計器参照?.リセット();

            // 章番号を初期値へ戻す
            if (GameManager.実例 != null)
            {
                GameManager.実例.章番号設定(初期章番号);
            }

            Debug.Log("【SaveSystem】セーブデータをリセットしました");
        }

        // ── 公開メソッド：セーブデータの存在確認 ──
        public bool セーブデータ存在確認()
        {
            return File.Exists(保存経路);
        }
    }
}
