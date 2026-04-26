using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DaiShukusei.Core
{
    // 計器（非殺傷ゲージ）の設定値
    // game_config.json の "gauge" 節を写像する
    public class 計器設定
    {
        public int 初期値;
        public int 最大値;
        public int 気絶加算;
        public int 殺傷減算;
        public int ボス非殺傷加算;
        public int 結末甲閾値;
        public int 結末乙閾値;
    }

    // 難易度ごとの設定値
    // クラス名は公開メソッド「難易度設定」と区別するため「難易度情報」とする
    public class 難易度情報
    {
        public bool 殺傷許可;
    }

    // 章ごとの構成情報
    // story_structure.json の "章" 配列要素を写像する
    public class 章設定
    {
        public int 番号;
        public string 名称;
        public List<string> 場面一覧;
        public string ボス;
        public string 完了条件;
    }

    // 結末ごとの判定条件
    // 必要計器値・必要選択は甲乙のみ、条件は丙のみが持つため任意項目とする
    public class 結末条件
    {
        public int? 必要計器値;
        public string 必要選択;
        public string 条件;
        public string 名称;
    }

    // ゲーム全体の中核管理クラス
    // 起動時にJSONを読み込み、場面遷移後も値を保持するシングルトン
    public class GameManager : MonoBehaviour
    {
        // ── シングルトン参照 ──
        public static GameManager 実例 { get; private set; }

        // ── JSONファイル名（拡張子なし）──
        // 直書きを避けるためInspectorから差替可能とする
        [SerializeField] private string 設定ファイル名 = "game_config";
        [SerializeField] private string 物語ファイル名 = "story_structure";

        // ── 設定JSONから読み込んだ内容 ──
        public 計器設定 計器 { get; private set; }
        public Dictionary<string, 難易度情報> 難易度表 { get; private set; }

        // ── 物語JSONから読み込んだ内容 ──
        public List<章設定> 章一覧 { get; private set; }
        public Dictionary<string, 結末条件> 結末表 { get; private set; }

        // ── 実行時状態 ──
        public int 現在章番号 { get; private set; }
        public string 現在難易度 { get; private set; }
        public bool 殺傷許可 { get; private set; }

        private void Awake()
        {
            // シングルトンの確立。重複した個体は破棄する
            if (実例 != null && 実例 != this)
            {
                Destroy(gameObject);
                return;
            }
            実例 = this;
            DontDestroyOnLoad(gameObject);

            // 起動時に設定と物語のJSONを読み込み内部状態を構築する
            設定読込();
            物語読込();
            初期状態適用();
        }

        // ── 設定JSONの読込 ──
        private void 設定読込()
        {
            string 内容 = JSON文字列取得(設定ファイル名);
            if (内容 == null) return;
            try
            {
                JObject 根 = JObject.Parse(内容);
                計器 = 根["gauge"]?.ToObject<計器設定>();
                難易度表 = 根["difficulty"]?.ToObject<Dictionary<string, 難易度情報>>();
            }
            catch (Exception 例外)
            {
                Debug.LogError("【GameManager】設定JSONの解析に失敗：" + 例外.Message);
            }
        }

        // ── 物語JSONの読込 ──
        private void 物語読込()
        {
            string 内容 = JSON文字列取得(物語ファイル名);
            if (内容 == null) return;
            try
            {
                JObject 根 = JObject.Parse(内容);
                章一覧 = 根["章"]?.ToObject<List<章設定>>();
                結末表 = 根["結末"]?.ToObject<Dictionary<string, 結末条件>>();
            }
            catch (Exception 例外)
            {
                Debug.LogError("【GameManager】物語JSONの解析に失敗：" + 例外.Message);
            }
        }

        // ── 起動直後の既定状態を整える ──
        // 章番号は物語データの先頭、難易度は難易度表の先頭を既定とする（直書き回避）
        private void 初期状態適用()
        {
            現在章番号 = (章一覧 != null && 章一覧.Count > 0) ? 章一覧[0].番号 : 0;

            if (難易度表 != null)
            {
                foreach (var 鍵 in 難易度表.Keys)
                {
                    難易度設定(鍵);
                    break;
                }
            }
        }

        // ── 公開メソッド：場面遷移 ──
        public void 場面読込(string 場面名)
        {
            if (string.IsNullOrEmpty(場面名))
            {
                Debug.LogError("【GameManager】場面名が指定されていない");
                return;
            }
            SceneManager.LoadScene(場面名);
        }

        // ── 公開メソッド：難易度切替 ──
        // 難易度名を受け取り、現在難易度と殺傷許可フラグを更新する
        public void 難易度設定(string 難易度名)
        {
            if (難易度表 == null || !難易度表.ContainsKey(難易度名))
            {
                Debug.LogError("【GameManager】未定義の難易度：" + 難易度名);
                return;
            }
            現在難易度 = 難易度名;
            殺傷許可 = 難易度表[難易度名].殺傷許可;
        }

        // ── 公開メソッド：殺傷許可フラグ取得 ──
        public bool 殺傷許可取得()
        {
            return 殺傷許可;
        }

        // ── 公開メソッド：章番号更新 ──
        // 章遷移時に他クラスから呼び出される
        public void 章番号設定(int 番号)
        {
            現在章番号 = 番号;
        }

        // ── JSON読込の共通処理 ──
        // 探索順：Resources → StreamingAssets/Data → Application.dataPath/Data
        // いずれにも存在しない場合は日本語のエラーを出力しnullを返す
        private string JSON文字列取得(string ファイル名)
        {
            // 一. Resources配下の TextAsset として読み込みを試行
            TextAsset 資源 = Resources.Load<TextAsset>(ファイル名);
            if (資源 != null)
            {
                return 資源.text;
            }

            // 二. ビルド後の StreamingAssets/Data 配下を試行
            string 経路1 = Path.Combine(Application.streamingAssetsPath, "Data", ファイル名 + ".json");
            if (File.Exists(経路1))
            {
                return File.ReadAllText(経路1);
            }

            // 三. Editor実行時の Assets/Data 配下を試行
            string 経路2 = Path.Combine(Application.dataPath, "Data", ファイル名 + ".json");
            if (File.Exists(経路2))
            {
                return File.ReadAllText(経路2);
            }

            Debug.LogError("【GameManager】JSONファイルが見つからない：" + ファイル名);
            return null;
        }
    }
}
