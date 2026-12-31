using System;
using System.Globalization;
using System.IO;
using System.Linq;

static class Labels {
    static readonly string[] en={
        "Mode Frame","Color {0}","No tint","Pause","Reset colors",
        "Exit","Waiting","Startup","Could not save. Changes apply to this session only.","Settings",
        "Color error","Start when I sign in to Windows","Start in the notification area without showing settings",
        "Hide to tray","Could not change automatic startup.","Title bar colors",
        "Auto-saved. Startup options apply at the next launch.","Resume",
        "Cannot read settings. Using defaults.","Startup unavailable. Check path, permissions and conflicts.",
        "Loaded the previous settings from the backup."
    };
    static readonly string[] ja={
        "アプリ色変え","{0}を着色する","着色なし","一時停止","色を初期値に戻す",
        "終了","待機中","起動時の動作","保存できません。今回のみ適用します。","設定",
        "着色エラー","Windowsへのサインイン時に自動起動する","起動時に設定画面を開かず通知領域に格納する",
        "通知領域に格納","自動起動設定を変更できませんでした。","タイトルバーの色",
        "設定は自動保存されます。起動設定は次回から適用されます。","再開",
        "設定を読み込めないため初期値を使用します。","自動起動を変更できません。場所・権限・登録名を確認してください。",
        "バックアップから前回の設定を読み込みました。"
    };
    static readonly string[] hans={
        "窗口配色","为 {0} 着色","不着色","暂停","重置颜色",
        "退出","等待中","启动选项","设置保存失败。更改仅在本次运行时有效。","设置",
        "着色失败","登录 Windows 时自动启动","启动后最小化到通知区域，不显示设置窗口",
        "最小化到通知区域","无法更改自动启动设置。","标题栏颜色",
        "设置会自动保存。启动选项在下次启动时生效。","继续",
        "无法读取设置。将使用默认值。","无法设置自动启动。请检查路径、权限和名称冲突。",
        "已从备份加载上一次的设置。"
    };
    static readonly string[] hant={
        "視窗配色","為 {0} 上色","不上色","暫停","重設顏色",
        "結束","等候中","啟動選項","無法儲存設定。變更僅適用於本次執行。","設定",
        "上色失敗","登入 Windows 時自動啟動","啟動後縮小至通知區域，不顯示設定視窗",
        "縮小至通知區域","無法變更自動啟動設定。","標題列顏色",
        "設定會自動儲存。啟動選項將於下次啟動時生效。","繼續",
        "無法讀取設定。將使用預設值。","無法設定自動啟動。請檢查路徑、權限和名稱衝突。",
        "已從備份載入上次的設定。"
    };
    static readonly string[] ko={
        "창 색상","{0} 색상 적용","색상 없음","일시 정지","색상 초기화",
        "종료","대기 중","시작 옵션","설정을 저장하지 못했습니다. 이번에만 적용됩니다.","설정",
        "색상 오류","Windows에 로그인할 때 자동 시작","시작할 때 설정 창을 열지 않고 알림 영역에 표시",
        "알림 영역으로","자동 시작 설정을 변경할 수 없습니다.","제목 표시줄 색상",
        "자동 저장됩니다. 시작 옵션은 다음 실행부터 적용됩니다.","다시 시작",
        "설정을 읽을 수 없어 기본값을 사용합니다.","자동 시작 불가. 경로, 권한 및 이름 중복을 확인하세요.",
        "백업에서 이전 설정을 불러왔습니다."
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
