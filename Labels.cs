using System;
using System.Globalization;
using System.IO;
using System.Linq;

static class Labels {
    static readonly string[] en={
        "ChatGPT・Codex色分け","Color {0}","No tint","Pause","Reset display",
        "Exit","Waiting","Startup","Could not save. Changes apply to this session only.","Settings",
        "Color error","Start when I sign in to Windows","Start in the notification area without showing settings",
        "Hide to tray","Could not change automatic startup.","Mode colors",
        "Auto-saved. Startup options apply at the next launch.","Resume",
        "Cannot read settings. Using defaults.","Startup unavailable. Check path, permissions and conflicts.",
        "Loaded the previous settings from the backup.",
        "Help and reports",
        "Contact BOOTH shop",
        "GitHub (public)",
        "Support ¥100",
        "For private help, use the shop contact link on BOOTH. Do not post logs on public GitHub issues.",
        "Local error log · No automatic sending",
        "Review up to 20 events (UTC, version, code). Paste only in a private BOOTH message.",
        "Copy log and open BOOTH",
        "Log unavailable. Check diagnostics.log.",
        "Could not open the browser.",
        "Copy failed. Nothing sent.",
        "Close",
        "Copied only. Use the shop contact link on BOOTH to paste and send privately.",
        "Mode", "Color", "Display", "Width", "Transparency %", "Windows default", "Top", "Frame", "Left", "Bottom", "Right", "Top + left", "All except Windows default use overlays. Width scales with display DPI.",
        "Updates", "Fully automatic", "Update on exit", "Ask before updating", "Manual", "Check now", "Update history", "Checking…", "Up to date", "Verified. Installs when you exit.", "Download, verify and install on exit?", "Check or verification failed. No update made.", "Installation failed. Check files and permissions.", "Updated", "Downloading and verifying…", "Automatic modes contact GitHub on startup. Hiding to tray does not exit.", "Local developer updates", "Automatic mode restarts the app when hidden. Manual mode never checks automatically.", "Later", "New version"
    };
    static readonly string[] ja={
        "ChatGPT・Codex色分け","{0}を着色する","着色なし","一時停止","表示を初期化",
        "終了","待機中","起動時の動作","保存できません。今回のみ適用します。","設定",
        "着色エラー","Windowsへのサインイン時に自動起動する","起動時に設定画面を開かず通知領域に格納する",
        "通知領域に格納","自動起動設定を変更できませんでした。","モード別の色分け",
        "設定は自動保存されます。起動設定は次回から適用されます。","再開",
        "設定を読み込めないため初期値を使用します。","自動起動を変更できません。場所・権限・登録名を確認してください。",
        "バックアップから前回の設定を読み込みました。",
        "お問い合わせ・診断ログ",
        "BOOTHに問い合わせ",
        "不具合報告（公開）",
        "開発応援 100円",
        "非公開の相談はBOOTHの「ショップへのお問い合わせ」から。GitHubの不具合報告は公開されるため、ログを貼らないでください。",
        "診断ログ（このPCに保存・自動送信なし）",
        "日時（UTC）・バージョン・エラーの種類を最新20件まで表示します。内容を確認し、BOOTHの非公開メッセージに貼り付けてください。",
        "ログをコピーしてBOOTHを開く",
        "ログを利用できません。diagnostics.log を確認してください。",
        "ブラウザーを開けませんでした。",
        "コピーできませんでした。送信されていません。",
        "閉じる",
        "コピーしました。まだ送信されていません。BOOTHの「ショップへのお問い合わせ」を開き、貼り付けて送信してください。",
        "着色するモード", "色", "表示方式", "幅", "透明度 %", "Windows 標準", "上部", "外枠", "左側", "下部", "右側", "上部＋左側", "Windows 標準以外は重ね合わせ。幅は画面の拡大率に合わせて調整されます。",
        "更新設定", "完全自動更新", "終了時に自動更新", "確認してから更新", "手動更新", "今すぐ確認", "更新履歴", "確認中…", "最新版です", "検証済み。終了時に更新します。", "ダウンロードして検証し、終了時に更新しますか？", "確認または検証に失敗しました。更新しません。", "適用できませんでした。ファイルと権限を確認してください。", "更新しました", "ダウンロード・検証中…", "手動以外は起動時にGitHubへ接続します。通知領域への格納では終了しません。", "開発用・ローカル更新", "完全自動では格納後に再起動します。手動では自動で確認しません。", "後で", "新版があります"
    };
    static readonly string[] hans={
        "ChatGPT・Codex色分け","为 {0} 着色","不着色","暂停","重置显示",
        "退出","等待中","启动选项","设置保存失败。更改仅在本次运行时有效。","设置",
        "着色失败","登录 Windows 时自动启动","启动后最小化到通知区域，不显示设置窗口",
        "最小化到通知区域","无法更改自动启动设置。","模式颜色",
        "设置会自动保存。启动选项在下次启动时生效。","继续",
        "无法读取设置。将使用默认值。","无法设置自动启动。请检查路径、权限和名称冲突。",
        "已从备份加载上一次的设置。",
        "联系与诊断",
        "联系 BOOTH 店铺",
        "GitHub 公开反馈",
        "支持开发 100日元",
        "请通过 BOOTH 店铺联系卖家。GitHub 反馈公开，请勿粘贴日志。",
        "本地诊断日志（不会自动发送）",
        "请确认最近 20 条记录（UTC 时间、版本和错误类型），仅粘贴到 BOOTH 私信。",
        "复制日志并打开 BOOTH",
        "无法使用日志，请检查 diagnostics.log。",
        "无法打开浏览器。",
        "复制失败，未发送。",
        "关闭",
        "已复制，尚未发送。请在 BOOTH 店铺联系卖家，粘贴并发送私信。",
        "模式", "颜色", "显示方式", "宽度", "透明度 %", "Windows 默认", "顶部", "边框", "左侧", "底部", "右侧", "顶部和左侧", "除 Windows 默认外均为叠加显示。宽度随显示比例缩放。",
        "更新设置", "全自动更新", "退出时自动更新", "更新前询问", "手动更新", "立即检查", "更新历史", "正在检查…", "已是最新版", "已验证，退出时更新。", "下载并验证，退出时更新吗？", "检查或验证失败，未更新。", "安装失败，请检查文件和权限。", "已更新", "正在下载和验证…", "除手动外，启动时会连接 GitHub。最小化到托盘不会退出。", "本地开发更新", "全自动模式会在隐藏后重启。手动模式不会自动检查。", "稍后", "有新版本"
    };
    static readonly string[] hant={
        "ChatGPT・Codex色分け","為 {0} 上色","不上色","暫停","重設顯示",
        "結束","等候中","啟動選項","無法儲存設定。變更僅適用於本次執行。","設定",
        "上色失敗","登入 Windows 時自動啟動","啟動後縮小至通知區域，不顯示設定視窗",
        "縮小至通知區域","無法變更自動啟動設定。","模式顏色",
        "設定會自動儲存。啟動選項將於下次啟動時生效。","繼續",
        "無法讀取設定。將使用預設值。","無法設定自動啟動。請檢查路徑、權限和名稱衝突。",
        "已從備份載入上次的設定。",
        "聯絡與診斷",
        "聯絡 BOOTH 商店",
        "GitHub 公開回報",
        "支持開發 100日圓",
        "請透過 BOOTH 商店聯絡賣家。GitHub 回報公開，請勿貼上紀錄。",
        "本機診斷紀錄（不會自動傳送）",
        "請確認最近 20 筆紀錄（UTC 時間、版本和錯誤類型），僅貼至 BOOTH 私訊。",
        "複製紀錄並開啟 BOOTH",
        "無法使用紀錄，請檢查 diagnostics.log。",
        "無法開啟瀏覽器。",
        "複製失敗，未傳送。",
        "關閉",
        "已複製，尚未傳送。請在 BOOTH 商店聯絡賣家，貼上並傳送私訊。",
        "模式", "顏色", "顯示方式", "寬度", "透明度 %", "Windows 預設", "頂部", "外框", "左側", "底部", "右側", "頂部和左側", "除 Windows 預設外均為疊加顯示。寬度隨顯示比例縮放。",
        "更新設定", "全自動更新", "結束時自動更新", "更新前詢問", "手動更新", "立即檢查", "更新歷程", "正在檢查…", "已是最新版", "已驗證，結束時更新。", "下載並驗證，結束時更新嗎？", "檢查或驗證失敗，未更新。", "安裝失敗，請檢查檔案和權限。", "已更新", "正在下載及驗證…", "除手動外，啟動時會連接 GitHub。縮小至通知區域不會結束。", "本機開發更新", "全自動模式會在隱藏後重新啟動。手動模式不會自動檢查。", "稍後", "有新版本"
    };
    static readonly string[] ko={
        "ChatGPT・Codex色分け","{0} 색상 적용","색상 없음","일시 정지","표시 초기화",
        "종료","대기 중","시작 옵션","설정을 저장하지 못했습니다. 이번에만 적용됩니다.","설정",
        "색상 오류","Windows에 로그인할 때 자동 시작","시작할 때 설정 창을 열지 않고 알림 영역에 표시",
        "알림 영역으로","자동 시작 설정을 변경할 수 없습니다.","모드별 색상",
        "자동 저장됩니다. 시작 옵션은 다음 실행부터 적용됩니다.","다시 시작",
        "설정을 읽을 수 없어 기본값을 사용합니다.","자동 시작 불가. 경로, 권한 및 이름 중복을 확인하세요.",
        "백업에서 이전 설정을 불러왔습니다.",
        "문의 및 진단 기록",
        "BOOTH 상점 문의",
        "GitHub 공개 신고",
        "개발 응원 100엔",
        "비공개 문의는 BOOTH 상점에서 하세요. 공개 GitHub에는 기록을 붙여넣지 마세요.",
        "로컬 진단 기록 (자동 전송 없음)",
        "최근 20건의 시간(UTC), 버전, 오류 유형을 확인하고 BOOTH 비공개 메시지에만 붙여넣으세요.",
        "기록 복사 후 BOOTH 열기",
        "diagnostics.log 파일을 확인하세요.",
        "브라우저를 열 수 없습니다.",
        "복사 실패. 전송되지 않았습니다.",
        "닫기",
        "복사했습니다. 아직 전송되지 않았습니다. BOOTH 상점 문의에 붙여넣고 전송하세요.",
        "모드", "색상", "표시 방식", "너비", "투명도 %", "Windows 기본값", "위쪽", "테두리", "왼쪽", "아래쪽", "오른쪽", "위쪽 + 왼쪽", "Windows 기본값 외에는 오버레이로 표시합니다. 너비는 화면 배율을 따릅니다.",
        "업데이트 설정", "완전 자동 업데이트", "종료 시 자동 업데이트", "업데이트 전에 확인", "수동 업데이트", "지금 확인", "업데이트 내역", "확인 중…", "최신 버전입니다", "검증 완료. 종료 시 업데이트합니다.", "다운로드 및 검증 후 종료 시 업데이트할까요?", "확인 또는 검증 실패. 업데이트하지 않았습니다.", "설치 실패. 파일과 권한을 확인하세요.", "업데이트 완료", "다운로드 및 검증 중…", "수동 외에는 시작 시 GitHub에 연결합니다. 트레이로 숨겨도 종료되지 않습니다.", "로컬 개발 업데이트", "완전 자동은 숨긴 후 다시 시작합니다. 수동은 자동 확인하지 않습니다.", "나중에", "새 버전"
    };
    static bool Traditional(string name){
        return name.StartsWith("zh-Hant") || name=="zh-TW" || name=="zh-HK" || name=="zh-MO";
    }
    internal static string FontName {
        get{
            var c=CultureInfo.CurrentUICulture;
            switch(c.TwoLetterISOLanguageName){
                case "ja":return "Yu Gothic UI";
                case "ko":return "Malgun Gothic";
                case "zh":return Traditional(c.Name)?"Microsoft JhengHei UI":"Microsoft YaHei UI";
                default:return "Segoe UI";
            }
        }
    }
    internal static string[] Get(CultureInfo c,string root){
        string[] table=en;
        switch(c.TwoLetterISOLanguageName){
            case "ja":table=ja;break;
            case "ko":table=ko;break;
            case "zh":table=Traditional(c.Name)?hant:hans;break;
        }
        var result=(string[])table.Clone();
        if(!c.Name.All(ch=>char.IsLetterOrDigit(ch)||ch=='-'))return result;
        var file=Path.Combine(root,"lang",c.Name+".txt");
        try{
            if(!File.Exists(file))return result;
            var lines=LocalFiles.ReadLines(file,16384);
            for(int i=0;i<Math.Min(result.Length,lines.Length);i++){
                string value=lines[i].Trim();
                if(value.Length==0 || value.Length>(i==0?20:100) || value.Any(char.IsControl))continue;
                if(i==1 && (value.Split(new[]{"{0}"},StringSplitOptions.None).Length!=2 ||
                    value.Replace("{0}","").IndexOfAny(new[]{'{','}'})>=0))continue;
                result[i]=value;
            }
        }catch(Exception){}
        return result;
    }
    public static readonly string[] Text=Get(CultureInfo.CurrentUICulture,AppDomain.CurrentDomain.BaseDirectory);
}
