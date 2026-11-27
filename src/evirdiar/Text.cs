using System.Globalization;

namespace Evirdiar;

internal static class Text
{
    public static string Translate(string english)
    {
        string[]? translations = english switch
        {
            "Read only" => new[] { "只读", "唯讀", "읽기 전용", "読み取り専用" },
            "Network drive" => ["网络驱动器", "網路磁碟機", "네트워크 드라이브", "ネットワークドライブ"],
            "Drive label (optional)" => ["驱动器名称（可选）", "磁碟機名稱（選用）", "드라이브 이름(선택 사항)", "ドライブ名（任意）"],
            "Reconnect automatically" => ["自动重新连接", "自動重新連線", "자동으로 다시 연결", "自動で再接続"],
            "Add a drive" => ["添加驱动器", "新增磁碟機", "드라이브 추가", "ドライブを追加"],
            "Configure storage" => ["配置存储", "設定儲存空間", "저장소 구성", "ストレージを設定"],
            "Storage" => ["存储", "儲存空間", "저장소", "ストレージ"],
            "Drive letter" => ["盘符", "磁碟機代號", "드라이브 문자", "ドライブ文字"],
            "No drives yet" => ["尚未添加驱动器", "尚未新增磁碟機", "아직 드라이브가 없습니다", "ドライブがありません"],
            "Configure storage to add your first connection." => ["点击「配置存储」添加第一个连接。", "點選「設定儲存空間」新增第一個連線。", "저장소를 구성하여 첫 연결을 추가하세요.", "ストレージを設定して最初の接続を追加します。"],
            "rclone is missing. Reinstall evirdiar." => ["缺少 rclone。请重新安装 evirdiar。", "缺少 rclone。請重新安裝 evirdiar。", "rclone이 없습니다. evirdiar를 다시 설치하세요.", "rclone が見つかりません。evirdiar を再インストールしてください。"],
            "Proxy URL (optional)" => ["代理 URL（可选）", "代理伺服器 URL（選用）", "프록시 URL(선택 사항)", "プロキシ URL（任意）"],
            "Save drive" => ["保存驱动器", "儲存磁碟機", "드라이브 저장", "ドライブを保存"],
            "Edit" => ["编辑", "編輯", "편집", "編集"],
            "Edit drive" => ["编辑驱动器", "編輯磁碟機", "드라이브 편집", "ドライブを編集"],
            "Cancel" => ["取消", "取消", "취소", "キャンセル"],
            "Start at sign-in" => ["登录时启动", "登入時啟動", "로그인 시 시작", "サインイン時に起動"],
            "Drives" => ["驱动器", "磁碟機", "드라이브", "ドライブ"],
            "Mounted" => ["已挂载", "已掛載", "마운트됨", "マウント済み"],
            "Connecting" => ["正在连接", "正在連線", "연결 중", "接続中"],
            "Disconnected" => ["已断开", "已中斷連線", "연결 끊김", "切断済み"],
            "Connect" => ["连接", "連線", "연결", "接続"],
            "Disconnect" => ["断开", "中斷連線", "연결 끊기", "切断"],
            "Open" => ["打开", "開啟", "열기", "開く"],
            "Open evirdiar" => ["打开 evirdiar", "開啟 evirdiar", "evirdiar 열기", "evirdiar を開く"],
            "Exit" => ["退出", "結束", "종료", "終了"],
            "Remove profile" => ["删除配置", "移除設定檔", "프로필 제거", "プロファイルを削除"],
            _ => null
        };
        var culture = CultureInfo.CurrentUICulture;
        while (!string.IsNullOrEmpty(culture.Name))
        {
            var index = culture.Name switch
            {
                "zh-Hans" => 0, "zh-Hant" => 1, "ko" => 2, "ja" => 3, _ => -1
            };
            if (index >= 0 && translations is not null) return translations[index];
            culture = culture.Parent;
        }
        return english;
    }
}
