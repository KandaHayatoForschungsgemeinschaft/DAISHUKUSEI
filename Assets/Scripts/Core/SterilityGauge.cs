using System;
using UnityEngine;

namespace DaiShukusei.Core
{
    // 非殺傷計器（潔白度ゲージ）の管理クラス
    // GameManager経由で game_config.json の gauge 節を取得し、
    // 加算・減算・記録を統括する。値の変化はイベントで通知する
    public class SterilityGauge : MonoBehaviour
    {
        // 現在の計器値（外部からは現在値取得で参照させる）
        private int 現在値;

        // 殺傷記録（リセットを除き true から false へ戻さない）
        private bool 殺傷記録;

        // 計器値変化通知イベント
        // 引数は変化後の計器値。HUD や EndingManager が購読する
        public event Action<int> 計器変化イベント;

        private void Start()
        {
            // GameManager の Awake 完了後に初期値を取得するため Start で実施
            初期化();
        }

        // 設定値を取得し、初期値を計器に適用する
        private void 初期化()
        {
            計器設定 設定 = 設定取得();
            if (設定 == null) return;

            現在値 = 設定.初期値;
            殺傷記録 = false;
            計器変化イベント?.Invoke(現在値);
        }

        // GameManager シングルトンから計器設定を引き出す共通処理
        // 取得不可の場合は日本語の警告を出力し null を返す
        private 計器設定 設定取得()
        {
            if (GameManager.実例 == null)
            {
                Debug.LogError("【SterilityGauge】GameManager の実例が見つからない");
                return null;
            }
            if (GameManager.実例.計器 == null)
            {
                Debug.LogError("【SterilityGauge】計器設定が GameManager に読み込まれていない");
                return null;
            }
            return GameManager.実例.計器;
        }

        // ── 公開メソッド：気絶攻撃に伴う加算 ──
        public void 気絶加算()
        {
            計器設定 設定 = 設定取得();
            if (設定 == null) return;

            現在値 = Mathf.Min(現在値 + 設定.気絶加算, 設定.最大値);
            計器変化イベント?.Invoke(現在値);
        }

        // ── 公開メソッド：殺傷に伴う減算と記録 ──
        public void 殺傷減算()
        {
            計器設定 設定 = 設定取得();
            if (設定 == null) return;

            現在値 = Mathf.Max(現在値 - 設定.殺傷減算, 0);
            殺傷記録 = true;
            計器変化イベント?.Invoke(現在値);
        }

        // ── 公開メソッド：ボス非殺傷撃破に伴う加算 ──
        public void ボス加算()
        {
            計器設定 設定 = 設定取得();
            if (設定 == null) return;

            現在値 = Mathf.Min(現在値 + 設定.ボス非殺傷加算, 設定.最大値);
            計器変化イベント?.Invoke(現在値);
        }

        // ── 公開メソッド：計器値の取得 ──
        public int 現在値取得()
        {
            return 現在値;
        }

        // ── 公開メソッド：殺傷記録の取得 ──
        public bool 殺傷記録確認()
        {
            return 殺傷記録;
        }

        // ── 公開メソッド：計器と記録の初期化 ──
        // 計器値を JSON の初期値へ戻し、殺傷記録を false に戻す
        public void リセット()
        {
            計器設定 設定 = 設定取得();
            if (設定 == null) return;

            現在値 = 設定.初期値;
            殺傷記録 = false;
            計器変化イベント?.Invoke(現在値);
        }
    }
}
