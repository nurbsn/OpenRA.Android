import os
import sys
import glob
from google.oauth2 import service_account
from googleapiclient.discovery import build
from googleapiclient.errors import HttpError
from googleapiclient.http import MediaFileUpload

PACKAGE_NAME = "eu.gfmm.nopenra"
KEY_FILE = "gen-lang-client-0077146295-3ea3b88c5e9f.json"
SCOPES = ['https://www.googleapis.com/auth/androidpublisher']

STORE_LISTINGS = {
    'pl-PL': {
        'title': 'Red Tide RTS: Classic Warfare',
        'shortDescription': 'Klasyczna gra RTS i strategia wojenna! Buduj bazy, walcz offline, bez P2W.',
        'fullDescription': (
            'Red Tide RTS to klasyczna, otwartoźródłowa gra strategiczna czasu rzeczywistego (RTS), '
            'zaprojektowana z myślą o ekranach dotykowych systemu Android.\n\n'
            'Poczuj klimat najlepszych strategii wojennych lat 90.: zbieraj surowce, buduj bazy, rozwijaj technologie '
            'i dowódź połączonymi siłami lądowymi, powietrznymi i morskimi. Całkowicie za darmo — bez reklam, '
            'bez sztucznych timerów, bez boosterów i bez pay-to-win!\n\n'
            'NAJWAŻNIEJSZE CECHY GRY RTS:\n'
            '• Czysta strategia czasu rzeczywistego (RTS): brak limitów energii i mikropłatności — liczy się wyłącznie taktyka, ekonomia i szybkość dowodzenia.\n'
            '• Budowanie baz i gospodarka: stawiaj elektrownie, koszary, rafinerie rudy, fabryki czołgów, radary i stocznie, zabezpieczając linie zaopatrzenia.\n'
            '• Bitwy pancerne, powietrzne i morskie: dowódź czołgami, artylerią, piechotą rakietową, śmigłowcami, myśliwcami oraz okrętami podwodnymi i krążownikami.\n'
            '• Potyczki OFFLINE z AI oraz Multiplayer: graj w dowolnym miejscu bez internetu w trybie Skirmish przeciwko botom AI lub dołączaj do serwerów wieloosobowych.\n'
            '• Taktyczne sterowanie dotykowe: płynne przesuwanie kamery palcem, zoom taktyczny dwoma palcami (pinch-to-zoom) i zaznaczanie ramką po przytrzymaniu.\n'
            '• Pasek dowodzenia i panel kolejki budowy: szybkie zaznaczanie wszystkich jednostek (ALL), rozpraszanie, anulowanie (X), 5 grup armii oraz wygodny panel kolejki z flagą zbiórki i zatwierdzaniem miejsca budowy (✓).\n'
            '• Wbudowany Menedżer Modów i Map: obsługa klasycznych modyfikacji (m.in. Red Alert, Tiberian Dawn, Dune 2000) oraz pobieranie map społeczności.\n'
            '• Wielojęzyczny interfejs: polski, angielski, niemiecki, hiszpański, francuski, portugalski, włoski i rosyjski.\n\n'
            'INFORMACJE PRAWNE I LICENCJA (GPLv3):\n'
            'Red Tide RTS jest niezależnym, tworzonym przez społeczność projektem opartym na otwartoźródłowym silniku OpenRA, '
            'rozpowszechnianym na warunkach licencji GNU General Public License v3.0 (GPLv3).\n'
            'Pełny kod źródłowy: https://github.com/nurbsn/OpenRA.Android\n\n'
            'OŚWIADCZENIE (DISCLAIMER):\n'
            'Ta aplikacja nie jest powiązana, autoryzowana ani wspierana przez Electronic Arts Inc., Westwood Studios '
            'ani oficjalnych twórców projektu OpenRA. Znaki towarowe Command & Conquer, Red Alert, Tiberian Dawn oraz Dune 2000 '
            'należą do ich prawowitych właścicieli i zostały użyte wyłącznie w celach informacyjnych.'
        )
    },
    'en-US': {
        'title': 'Red Tide RTS: Classic Warfare',
        'shortDescription': 'Classic pure RTS strategy game! Build bases, command armies offline, no P2W.',
        'fullDescription': (
            'Red Tide RTS is a classic, touch-optimized real-time strategy (RTS) game '
            'powered by an open-source tactical engine.\n\n'
            'Experience pure 90s-era retro RTS warfare: harvest resources, construct bases, unlock tech trees, '
            'and command combined land, air, and naval armies. 100% free and open-source — no ads, no timers, '
            'no boosters, and zero pay-to-win!\n\n'
            'PURE RTS STRATEGY FEATURES:\n'
            '• Classic Real-Time Strategy: no energy bars, no waiting timers, no microtransactions — pure skill, tactics, and battlefield control.\n'
            '• Base Building & Economy: construct power plants, barracks, ore refineries, war factories, radar domes, and naval shipyards to power your war machine.\n'
            '• Land, Air & Naval Warfare: command tanks, mobile artillery, rocket infantry, helicopters, jet fighters, submarines, and cruisers.\n'
            '• Offline Skirmish & Online Multiplayer: battle intelligent AI commanders completely offline anywhere, or join community multiplayer matches.\n'
            '• Touch-First Tactical Controls: smooth one-finger camera panning, pinch-to-zoom tactical view, hold-to-box-select with visual feedback, and direct unit micro-control.\n'
            '• Quick Command Bar & Production Panel: instant select-all (ALL), scatter, deselect (X), 5 army control groups, and a dedicated touch queue panel with rally-point flag and building placement confirmation (✓).\n'
            '• In-Game Mod & Map Manager: switch between classic strategy mods (Red Alert, Tiberian Dawn, Dune 2000) and download custom community maps.\n'
            '• Multilingual Interface: supports English, Polish, German, Spanish, French, Portuguese, Italian, and Russian.\n\n'
            'OPEN SOURCE & LICENSE (GPLv3):\n'
            'Red Tide RTS is an independent community project powered by the open-source OpenRA engine, licensed under the GNU General Public License v3.0 (GPLv3).\n'
            'Source code: https://github.com/nurbsn/OpenRA.Android\n\n'
            'LEGAL DISCLAIMER:\n'
            'This application is an independent community project and is not affiliated with, endorsed, or sponsored by Electronic Arts Inc., '
            'Westwood Studios, or the official OpenRA developers. Command & Conquer, Red Alert, Tiberian Dawn, and Dune 2000 are registered '
            'trademarks of their respective owners and are mentioned solely for compatibility and reference purposes.'
        )
    },
    'tr-TR': {
        'title': 'Red Tide RTS: Classic Warfare',
        'shortDescription': 'Klasik gerçek zamanlı strateji (RTS)! Üs kur, çevrimdışı savaş, P2W yok!',
        'fullDescription': (
            'Red Tide RTS, Android dokunmatik ekranlar için optimize edilmiş açık kaynaklı, klasik bir '
            'gerçek zamanlı strateji (RTS) oyunudur.\n\n'
            '90\'ların efsanevi strateji oyunlarının ruhunu yaşa: kaynak topla, üs inşa et, teknoloji ağacını aç ve '
            'kara, hava ve deniz ordularına komuta et. Tamamen ücretsiz — reklam yok, bekleme sayacı yok, '
            'pay-to-win yok!\n\n'
            'SAF RTS STRATEJİ ÖZELLİKLERİ:\n'
            '• Klasik Gerçek Zamanlı Strateji (RTS): enerji sınırı veya mikro ödeme yok — sadece taktik ve komuta becerisi.\n'
            '• Üs Kurma ve Ekonomi: santraller, kışlalar, maden rafinerileri, tank fabrikaları, radar ve tersaneler inşa et.\n'
            '• Kara, Hava ve Deniz Savaşları: tanklar, toplar, piyadeler, helikopterler, jetler, denizaltılar ve kruvazörler.\n'
            '• Çevrimdışı Çarpışma ve Çok Oyunculu: internetsiz her yerde yapay zekaya karşı oyna veya çevrimiçi maçlara katıl.\n'
            '• Dokunmatik Taktik Kontroller: tek parmakla kamera kaydırma, iki parmakla yakınlaştırma ve basılı tutarak kutu seçimi.\n'
            '• Hızlı Komut Çubuğu ve Üretim Paneli: tümünü seç (ALL), dağıt, iptal (X), 5 ordu grubu ve onaylı (✓) bina yerleştirme.\n'
            '• Mod ve Harita Yöneticisi: klasik modlar arasında geçiş yap (Red Alert, Tiberian Dawn, Dune 2000) ve harita indir.\n'
            '• Çoklu Dil Desteği: Türkçe, İngilizce, Lehçe, Almanca, İspanyolca, Fransızca, Portekizce, İtalyanca, Rusça, Çince ve Japonca.\n\n'
            'AÇIK KAYNAK VE LİSANS (GPLv3):\n'
            'Red Tide RTS, GNU GPLv3 lisansı altında açık kaynaklı OpenRA motoru üzerine kurulmuş bağımsız bir topluluk projesidir.\n'
            'Kaynak kodu: https://github.com/nurbsn/OpenRA.Android\n\n'
            'YASAL UYARI:\n'
            'Bu uygulama Electronic Arts Inc., Westwood Studios veya resmi OpenRA geliştiricileri ile bağlantılı değildir. '
            'Command & Conquer, Red Alert, Tiberian Dawn ve Dune 2000 ticari markaları ilgili sahiplerine aittir.'
        )
    },
    'zh-CN': {
        'title': 'Red Tide RTS: Classic Warfare',
        'shortDescription': '经典纯正RTS即时战略手游！建造基地、离线遭遇战，无氪金无广告！',
        'fullDescription': (
            'Red Tide RTS 是一款专为 Android 触屏优化的经典开源即时战略（RTS）游戏。\n\n'
            '重温 90 年代经典战争策略玩法：采集矿产资源、建造基地、解锁科技树，并指挥陆军、空军与海军协同作战。'
            '100% 免费开源——无广告、无体力等待时间、零氪金（No Pay-to-Win）！\n\n'
            '纯正即时战略（RTS）特色：\n'
            '• 经典即时战略：没有能量条、没有加速道具或内购——纯粹依靠战术与微操实力取胜。\n'
            '• 基地建设与经济：建造发电厂、兵营、矿石精炼厂、战车工厂、雷达站和造船厂，稳固资源补给线。\n'
            '• 陆海空立体战争：指挥主战坦克、机动火炮、火箭步兵、武装直升机、喷气战机、潜艇与巡洋舰。\n'
            '• 离线遭遇战与多人联机：无需网络即可随时离线对战 AI 电脑指挥官，或加入玩家多人联机对战。\n'
            '• 触屏战术操控：单指流畅拖动视角、双指捏合战术缩放、长按矩形框选单位与精确指挥。\n'
            '• 快捷指令栏与建造面板：一键全选（ALL）、散开、取消（X）、5 组部队编队、集结点旗帜及建造确认按钮（✓）。\n'
            '• 内置模组与地图管理器：支持切换经典战略模组（Red Alert、Tiberian Dawn、Dune 2000）并下载社区地图。\n'
            '• 多语言界面：支持简体中文、英语、日语、土耳其语、波兰语、德语、法语、西班牙语、葡萄牙语、意大利语和俄语。\n\n'
            '开源与许可协议（GPLv3）：\n'
            'Red Tide RTS 是基于开源 OpenRA 引擎构建的独立社区项目，遵循 GNU GPLv3 协议发布。\n'
            '源代码：https://github.com/nurbsn/OpenRA.Android\n\n'
            '法律免责声明：\n'
            '本应用为独立社区项目，与 Electronic Arts Inc.、Westwood Studios 或 OpenRA 官方开发团队无隶属、赞助或授权关系。'
            'Command & Conquer、Red Alert、Tiberian Dawn 和 Dune 2000 为其各自所有者的注册商标，此处仅作兼容性说明。'
        )
    },
    'zh-TW': {
        'title': 'Red Tide RTS: Classic Warfare',
        'shortDescription': '經典純正RTS即時戰略遊戲！建造基地、離線對戰AI，無課金無廣告！',
        'fullDescription': (
            'Red Tide RTS 是一款專為 Android 觸控螢幕優化的經典開源即時戰略（RTS）遊戲。\n\n'
            '重溫 90 年代經典戰爭策略體驗：採集資源、建造基地、解鎖科技樹，並指揮陸海空聯軍作戰。'
            '100% 免費開源——無廣告、無等待計時器、無課金制（No Pay-to-Win）！\n\n'
            '純正 RTS 即時戰略特色：\n'
            '• 經典即時戰略：沒有體力限制或付費強化，全憑戰術規劃與臨場指揮取勝。\n'
            '• 基地建設與經濟：建造發電廠、兵營、礦石精煉廠、戰車工廠、雷達與造船廠。\n'
            '• 陸海空全面戰爭：指揮坦克、自走砲、火箭步兵、武裝直升機、戰機、潛艦與巡洋艦。\n'
            '• 離線遭遇戰與多人連線：無需網路即可離線挑戰 AI 指揮官，或加入多人連線對戰。\n'
            '• 觸控戰術操作：單指滑動平移、雙指縮放視角、長按框選部隊與直接微操。\n'
            '• 快捷指令與建造面板：一鍵全選（ALL）、散開、取消（X）、5 組編隊與建造確認按鈕（✓）。\n'
            '• 內建模組與地圖管理器：支援經典戰略模組（Red Alert、Tiberian Dawn、Dune 2000）及社群地圖下載。\n\n'
            '開源與授權條款（GPLv3）：\n'
            'Red Tide RTS 基於開源 OpenRA 引擎開發，依 GNU GPLv3 授權條款釋出。\n'
            '原始碼：https://github.com/nurbsn/OpenRA.Android\n\n'
            '免責聲明：\n'
            '本應用為獨立社群專案，與 Electronic Arts Inc.、Westwood Studios 或 OpenRA 官方團隊無關。'
            'Command & Conquer、Red Alert、Tiberian Dawn 及 Dune 2000 為其各自擁有者之註冊商標。'
        )
    },
    'ja-JP': {
        'title': 'Red Tide RTS: Classic Warfare',
        'shortDescription': '本格クラシックRTS戦略ゲーム！基地建設＆オフライン対戦、無課金・広告なし！',
        'fullDescription': (
            'Red Tide RTS は Android のタッチ操作に最適化された、オープンソースの本格リアルタイムストラテジー（RTS）ゲームです。\n\n'
            '90年代の名作戦略ゲームの醍醐味を体験しよう：資源を採掘し、基地を建設し、技術ツリーを解放して、'
            '陸・海・空の部隊を指揮して敵陣を制圧。完全無料・オープンソースで、広告や待ち時間タイマー、Pay-to-Win 要素は一切ありません！\n\n'
            '本格 RTS の主な特徴：\n'
            '• 純粋なリアルタイムストラテジー：スタミナ制限や課金ブーストなし、純粋な戦略と操作技術で勝負。\n'
            '• 基地建設と経済運営：発電所、兵舎、鉱石精製所、戦車工場、レーダー、造船所を建設。\n'
            '• 陸・海・空の総力戦：戦車、自走砲、ロケット歩兵、攻撃ヘリ、戦闘機、潜水艦、巡洋艦を指揮。\n'
            '• オフラインスカーミッシュ＆マルチプレイ：ネット接続なしでいつでも AI と対戦可能。オンライン対戦にも対応。\n'
            '• タッチ操作に最適化：指1本のカメラ移動、2本指ピンチズーム、長押し範囲選択など直感的な操作を実現。\n'
            '• クイックコマンド＆生産パネル：全選択（ALL）、散開、キャンセル（X）、5つの部隊グループ、建設確定ボタン（✓）を搭載。\n'
            '• MOD・マップ管理機能：定番戦略 MOD（Red Alert、Tiberian Dawn、Dune 2000）の切り替えやカスタムマップの導入に対応。\n'
            '• 多言語対応：日本語、英語、中国語、トルコ語、ポーランド語、ドイツ語、スペイン語、フランス語、ポルトガル語、イタリア語、ロシア語。\n\n'
            'オープンソース＆ライセンス（GPLv3）：\n'
            'Red Tide RTS はオープンソースの OpenRA エンジンを基盤とした独立コミュニティプロジェクトであり、GNU GPLv3 のもとで公開されています。\n'
            'ソースコード：https://github.com/nurbsn/OpenRA.Android\n\n'
            '免責事項：\n'
            '本アプリは独立したコミュニティプロジェクトであり、Electronic Arts Inc.、Westwood Studios、または公式 OpenRA 開発チームとは一切関係ありません。'
            'Command & Conquer、Red Alert、Tiberian Dawn、Dune 2000 は各権利者の登録商標です。'
        )
    },
    'no-NO': {
        'title': 'Red Tide RTS: Classic Warfare',
        'shortDescription': 'Klassisk sanntidsstrategi (RTS)! Bygg baser, kjemp offline, ingen P2W!',
        'fullDescription': (
            'Red Tide RTS er et klassisk sanntidsstrategispill (RTS) med åpen kildekode, '
            'optimalisert for berøringsskjermer på Android.\n\n'
            'Opplev ekte 90-talls RTS-krigføring: samle ressurser, bygg baser, lås opp teknologitrær og kommander '
            'hærer til lands, til sjøs og i luften. 100 % gratis — uten reklame, uten ventetidtakere og uten pay-to-win!\n\n'
            'EKTE RTS-STRATEGIFUNKSJONER:\n'
            '• Klassisk sanntidsstrategi (RTS): ingen energibegrensninger eller mikrotransaksjoner — kun taktikk og ferdigheter.\n'
            '• Basebygging og økonomi: bygg kraftverk, brakker, malmraffinerier, stridsvognfabrikker, radar og skipsverft.\n'
            '• Land-, luft- og sjøkrig: kommander stridsvogner, artilleri, rakettinfanteri, helikoptre, jagerfly, ubåter og kryssere.\n'
            '• Offline trefning og flerspiller: spill uten internett mot smart AI overalt, eller bli med i flerspillerkamper.\n'
            '• Berøringsvennlige kontroller: jevn kamerapanorering med én finger, klyp-for-å-zoome og hold-for-å-merke.\n'
            '• Hurtiglinje og produksjonspanel: velg alle (ALL), spre enheter, avbryt (X), 5 enhetsgrupper og bekreftet plassering (✓).\n'
            '• Innebygd mod- og kartbehandler: bytt mellom klassiske strategimods (Red Alert, Tiberian Dawn, Dune 2000) og last ned kart.\n'
            '• Flerspråklig grensesnitt: norsk, engelsk, polsk, tysk, spansk, fransk, portugisisk, italiensk, russisk, tyrkisk, kinesisk og japansk.\n\n'
            'ÅPEN KILDEKODE OG LISENS (GPLv3):\n'
            'Red Tide RTS er et uavhengig fellesskapsprosjekt basert på OpenRA-motoren under GNU General Public License v3.0 (GPLv3).\n'
            'Kildekode: https://github.com/nurbsn/OpenRA.Android\n\n'
            'ANSVARSFRASKRIVELSE (DISCLAIMER):\n'
            'Denne appen er ikke tilknyttet, godkjent eller sponset av Electronic Arts Inc., Westwood Studios eller de offisielle OpenRA-utviklerne. '
            'Command & Conquer, Red Alert, Tiberian Dawn og Dune 2000 er registrerte varemerker som tilhører sine respektive eiere.'
        )
    }
}


def find_aab():
    patterns = [
        os.path.join("bin", "net10.0-android", "publish", "*Signed.aab"),
        os.path.join("bin", "Release", "net10.0-android", "publish", "*Signed.aab"),
        os.path.join("bin", "Release", "net10.0-android", "**", "*Signed.aab"),
        os.path.join("bin", "net10.0-android", "**", "*Signed.aab"),
        os.path.join("OpenRA.Android", "bin", "Release", "net10.0-android", "**", "*Signed.aab"),
    ]
    all_matches = []
    for pattern in patterns:
        matches = glob.glob(pattern, recursive=True)
        all_matches.extend(matches)
    if all_matches:
        all_matches = list(set(all_matches))
        all_matches.sort(key=os.path.getmtime, reverse=True)
        return all_matches[0]
    return None


def upload_bundle(aab_path=None, track='internal', status='completed', update_listings=False):
    if not os.path.exists(KEY_FILE):
        print(f"BLAD: Nie znaleziono pliku klucza API: {KEY_FILE}")
        sys.exit(1)

    if not aab_path:
        aab_path = find_aab()

    if not aab_path or not os.path.exists(aab_path):
        print("BLAD: Nie znaleziono pliku AAB do wyslania!")
        print("Uruchom najpierw: .\\build-android-release.ps1, aby zbudowac paczke.")
        sys.exit(1)

    print("=== Automatyczny upload nOpenRA Mobile do Google Play Console ===")
    print(f"Pakiet (ApplicationId): {PACKAGE_NAME}")
    print(f"Plik paczki: {aab_path}")
    print(f"Rozmiar: {os.path.getsize(aab_path) / (1024*1024):.2f} MB")
    print(f"Sciezka (Track): {track}")

    # Weryfikacja czy paczka nie jest przypadkiem podpisana kluczem debug
    try:
        import zipfile
        with zipfile.ZipFile(aab_path, 'r') as z:
            names = z.namelist()
            if any('ANDROIDD.RSA' in n or 'ANDROIDD.SF' in n for n in names):
                print("\n[BLAD KRYTYCZNY] Wykryto podpis kluczem debugującym Android Debug (ANDROIDD.RSA)!")
                print("Paczka musi być podpisana oficjalnym kluczem produkcyjnym (nopenra-upload.keystore).")
                print("Uruchom skrypt .\\build-android-release.ps1 i podaj poprawne hasło do magazynu kluczy.")
                sys.exit(1)
    except Exception as sig_check_err:
        print(f"Ostrzeżenie przy sprawdzaniu podpisu paczki: {sig_check_err}")

    try:
        credentials = service_account.Credentials.from_service_account_file(
            KEY_FILE, scopes=SCOPES
        )
        service = build('androidpublisher', 'v3', credentials=credentials)

        print("\n1. Tworzenie sesji edycji w Google Play...")
        edit = service.edits().insert(body={}, packageName=PACKAGE_NAME).execute()
        edit_id = edit['id']
        print(f"   Sesja utworzona (Edit ID: {edit_id})")

        if update_listings:
            print("\n2. Aktualizacja opisow w sklepie (pl-PL oraz en-US)...")
            for lang, listing_data in STORE_LISTINGS.items():
                try:
                    service.edits().listings().update(
                        packageName=PACKAGE_NAME,
                        editId=edit_id,
                        language=lang,
                        body=listing_data
                    ).execute()
                    print(f"   Zaktualizowano karte sklepu dla jezyka: {lang}")
                except Exception as listing_err:
                    print(f"   Ostrzezenie (pominieto opis {lang}): {listing_err}")

        print("\n3. Przesylanie pakietu AAB do Google Play (moze zajac kilkadziesiat sekund)...")
        version_code = None
        try:
            media = MediaFileUpload(aab_path, mimetype='application/octet-stream', resumable=True)
            bundle_req = service.edits().bundles().upload(
                packageName=PACKAGE_NAME,
                editId=edit_id,
                media_body=media
            )
            bundle_resp = bundle_req.execute()
            version_code = bundle_resp.get('versionCode')
            sha256 = bundle_resp.get('sha256')
            print(f"   SUKCES! Pakiet przeslany! Kod wersji (VersionCode): {version_code}")
            print(f"   SHA-256: {sha256}")
        except HttpError as upload_err:
            err_text = upload_err.content.decode('utf-8', errors='ignore')
            if 'already been used' in err_text:
                bundles_list = service.edits().bundles().list(packageName=PACKAGE_NAME, editId=edit_id).execute()
                existing_bundles = bundles_list.get('bundles', [])
                if existing_bundles:
                    version_code = existing_bundles[-1].get('versionCode')
                    print(f"   Pakiet z kodem wersji {version_code} znajduje sie juz w Google Play Console – uzywam istniejacego pakietu.")
                else:
                    raise
            else:
                print(f"\n[BLAD PRZESYLANIA PAKIETU DO GOOGLE PLAY]\nKod HTTP: {upload_err.status_code}\nOdpowiedź Google: {err_text}")
                raise

        print(f"\n4. Przypisywanie wersji {version_code} do sciezki '{track}'...")
        release_notes = [
            {
                'language': 'pl-PL',
                'text': 'Wersja 1.0.12: nowe zdalne repozytorium modów w aplikacji (C&C Tiberian Dawn, Dune 2000, Polanie, OpenSA, OpenHV, Tiberian Dawn HD, Sole Survivor, OpenDR, RA Classic, Sungrid Protocol i inne) z przyciskiem usuwania, odchudzona paczka startowa tylko z Red Alert, większy zoom kamery, 4 nowe języki (chiński, japoński, turecki, norweski) z obsługą czcionek CJK, pionowe menu szybkich akcji, „Wieści z pola bitwy” z GitHuba oraz poprawki stabilności z OpenRA.'
            },
            {
                'language': 'en-US',
                'text': 'Version 1.0.12: built-in remote Mod Repository (Tiberian Dawn, Dune 2000, Polanie, OpenSA, OpenHV, Tiberian Dawn HD, Sole Survivor, OpenDR, RA Classic, Sungrid Protocol & more) with mod Delete button, slimmer Red Alert-only base package, higher max camera zoom, 4 new languages (Chinese, Japanese, Turkish, Norwegian) with CJK font fallback, unified vertical quick action bar, GitHub Battlefield News feed, and OpenRA stability fixes.'
            }
        ]

        track_body = {
            'track': track,
            'releases': [{
                'name': f"{version_code} (1.0.{version_code - 1})",
                'versionCodes': [str(version_code)],
                'status': status,
                'releaseNotes': release_notes
            }]
        }

        try:
            service.edits().tracks().update(
                packageName=PACKAGE_NAME,
                editId=edit_id,
                track=track,
                body=track_body
            ).execute()
            print(f"   Przypisano wersje do sciezki '{track}' ze statusem '{status}'.")
        except HttpError as track_err:
            track_err_text = track_err.content.decode('utf-8', errors='ignore')
            if 'draft' not in status and ('draft' in track_err_text.lower() or 'not allowed' in track_err_text.lower()):
                print("   Aplikacja wymaga statusu 'draft' w Google Play – zapisuje wydanie ze statusem 'draft'...")
                track_body['releases'][0]['status'] = 'draft'
                service.edits().tracks().update(
                    packageName=PACKAGE_NAME,
                    editId=edit_id,
                    track=track,
                    body=track_body
                ).execute()
                print(f"   Przypisano wersje do sciezki '{track}' ze statusem 'draft'.")
            else:
                raise

        print("\n5. Zatwierdzanie zmian w Google Play Console (Commit)...")
        try:
            service.edits().commit(packageName=PACKAGE_NAME, editId=edit_id).execute()
        except HttpError as commit_err:
            commit_text = commit_err.content.decode('utf-8', errors='ignore')
            if 'changesnotsentforreview' in commit_text.lower():
                service.edits().commit(packageName=PACKAGE_NAME, editId=edit_id, changesNotSentForReview=True).execute()
            elif 'draft' not in track_body['releases'][0]['status'] and 'draft' in commit_text.lower():
                print("   Zmiana statusu wydania na 'draft' z powodu wymogow Google Play...")
                track_body['releases'][0]['status'] = 'draft'
                service.edits().tracks().update(
                    packageName=PACKAGE_NAME,
                    editId=edit_id,
                    track=track,
                    body=track_body
                ).execute()
                try:
                    service.edits().commit(packageName=PACKAGE_NAME, editId=edit_id).execute()
                except Exception:
                    service.edits().commit(packageName=PACKAGE_NAME, editId=edit_id, changesNotSentForReview=True).execute()
            else:
                raise
        print("   SUKCES! Zmiany zostaly zatwierdzone w Google Play Console!")
        print("\n========================================================")
        print(f"Wersja {version_code} zostala pomyslnie zapisana w Google Play!")
        print("========================================================")

    except Exception as e:
        print(f"\nBLAD PODCZAS PRZESYLANIA: {e}")
        sys.exit(1)


def update_listings_only():
    if not os.path.exists(KEY_FILE):
        print(f"BLAD: Nie znaleziono pliku klucza API: {KEY_FILE}")
        sys.exit(1)

    print("=== Aktualizacja opisów w Google Play (bez wgrywania nowej paczki AAB) ===")
    print(f"Pakiet (ApplicationId): {PACKAGE_NAME}")

    try:
        credentials = service_account.Credentials.from_service_account_file(
            KEY_FILE, scopes=SCOPES
        )
        service = build('androidpublisher', 'v3', credentials=credentials)

        print("\n1. Tworzenie sesji edycji w Google Play...")
        edit = service.edits().insert(body={}, packageName=PACKAGE_NAME).execute()
        edit_id = edit['id']
        print(f"   Sesja utworzona (Edit ID: {edit_id})")

        print("\n2. Zapisywanie zoptymalizowanych opisów ASO (pl-PL oraz en-US)...")
        for lang, listing_data in STORE_LISTINGS.items():
            try:
                service.edits().listings().update(
                    packageName=PACKAGE_NAME,
                    editId=edit_id,
                    language=lang,
                    body=listing_data
                ).execute()
                print(f"   [OK] Zaktualizowano kartę sklepu dla języka: {lang}")
            except Exception as listing_err:
                print(f"   [BŁĄD] Nie udało się zaktualizować {lang}: {listing_err}")

        print("\n3. Zatwierdzanie zmian w Google Play Console (Commit)...")
        try:
            service.edits().commit(packageName=PACKAGE_NAME, editId=edit_id).execute()
        except HttpError as commit_err:
            commit_text = commit_err.content.decode('utf-8', errors='ignore')
            if 'changesnotsentforreview' in commit_text.lower():
                service.edits().commit(packageName=PACKAGE_NAME, editId=edit_id, changesNotSentForReview=True).execute()
            else:
                raise

        print("\n========================================================")
        print("SUKCES! Opisy i słowa kluczowe w Sklepie Play zostały zaktualizowane!")
        print("========================================================")

    except Exception as e:
        print(f"\nBLAD PODCZAS AKTUALIZACJI OPISOW: {e}")
        sys.exit(1)


if __name__ == '__main__':
    import argparse
    parser = argparse.ArgumentParser(description="Upload nOpenRA Mobile AAB to Google Play Console")
    parser.add_argument("aab", nargs="?", default=None, help="Path to .aab file or track name (internal/production)")
    parser.add_argument("--track", default="internal", choices=["internal", "production", "alpha", "beta"], help="Track to assign (default: internal)")
    parser.add_argument("--status", default="completed", choices=["completed", "draft", "halted", "inProgress"], help="Release status (default: completed)")
    parser.add_argument("--update-listings", action="store_true", default=False, help="Update store listing descriptions")
    parser.add_argument("--listings-only", action="store_true", default=False, help="Update store listings ONLY (without uploading AAB)")
    args, unknown = parser.parse_known_args()

    if args.listings_only:
        update_listings_only()
        sys.exit(0)

    aab_path = args.aab
    track_name = args.track
    if aab_path in ["internal", "production", "alpha", "beta"]:
        track_name = aab_path
        aab_path = None

    upload_bundle(aab_path=aab_path, track=track_name, status=args.status, update_listings=args.update_listings)
