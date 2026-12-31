Added ROG Edition 20 ARGB 140 - Eye / 新增 140 mm 大眼睛风扇。
RC15.16 R3 | Packaging update / 安装包更新
旧版用户请先用原安装包恢复，再安装本版。
Restore any previous version with its original installer before installing R3.

﻿ROG Edition 20 | PC Building Simulator 2 | 1.17.0 RC15.16
Unofficial Windows x64 test release / 非官方测试版

中文安装指南
1. 仅适用于 Windows 64 位。先备份游戏存档，建议使用独立自由装机存档。旧版用户先通过旧版恢复工具退回原版硬件资源并移出旧 ROG20Crate 插件。不要与修改相同资源的 MOD 混装。
2. 安装 64 位 Python 3.11 或更新版本，安装时勾选 Add Python to PATH。推荐 3.12。导入自定义图片可选安装 Pillow，在终端运行 python -m pip install Pillow。
3. 下载下面链接的 BepInEx 6 IL2CPP Windows x64 build 794，解压到 PCBS2.exe 所在目录。已有同版本可跳过。手动运行游戏至主菜单并正常退出，等待首次生成 BepInEx/interop。
4. 把本 ZIP 完整解压到游戏目录之外，在含 setup.py 的文件夹打开终端。运行 python -I -B -X utf8 setup.py Check，粘贴 PCBS2.exe 所在文件夹路径并回车。首次显示 Original 正常。若报错请勿强装。
5. 运行 python -I -B -X utf8 setup.py Install，再次粘贴游戏根目录。看到 Install OK 后再运行 python -I -B -X utf8 setup.py Check，应全部显示 Installed。手动启动游戏，在自由装机搜索 ROG 或 Edition 20。虚拟电脑内通过添加程序安装 ARMOURY CRATE。
6. 保留游戏目录内的 ROG20-RC1516-original。卸载前先移除存档中的模组零件或使用安装前存档，退出游戏后运行 python -I -B -X utf8 setup.py Restore。该操作保留加载器、设置和其他插件。含模组零件的存档卸载后可能无法读取。
版本限制：仅接受匹配的四个原版资源 SHA256。版本不同、已装旧版或文件冲突会拒绝安装。不要跳过校验。仅支持手动安装。安装器不会启动游戏或修改存档。

BepInEx 6 IL2CPP x64 be.794
https://builds.bepinex.dev/projects/bepinex_be/794/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794%2B54792c7.zip
Python https://www.python.org/downloads/windows/

English installation
1. Back up your saves and start with clean game assets. Restore older ROG versions and remove the previous ROG20Crate plugin first. Use a separate Free Build save.
2. Install 64-bit Python 3.11+ on PATH (3.12 recommended). Optional custom image import requires Pillow. Run python -m pip install Pillow.
3. Extract the BepInEx build linked above next to PCBS2.exe. Launch once to the main menu and exit normally to generate interop files.
4. Extract this complete ZIP outside the game. Open a terminal in the folder containing setup.py. Run python -I -B -X utf8 setup.py Check and paste the folder containing PCBS2.exe. Original is expected on a clean install. Run python -I -B -X utf8 setup.py Install with the same folder, then python -I -B -X utf8 setup.py Check again. Expect Installed for all 33 files.
5. Search for ROG in Free Build. Use Add Programs on a virtual PC for ARMOURY CRATE.
6. Keep ROG20-RC1516-original in your game folder. Remove modded parts or revert to pre-mod saves before uninstalling. Exit PCBS2 and run python -I -B -X utf8 setup.py Restore. BepInEx and other plugins remain installed.
Manual installation only. Only matching original game files are supported. Do not bypass hash checks. Saves using mod parts may fail to load without the mod. This RC still needs live testing of standoffs, wiring animations and mixed-case compatibility.


RC15.16 • Language / 语言 / 語言
ARMOURY CRATE > Settings > Language. Click to cycle Auto, Simplified Chinese, Traditional Chinese and English. Auto follows the game, with English fallback. Reopen the app after changing the game language. Product model names stay in English.
奥创中心 → 设置 → Language。点击依次切换跟随游戏、简体中文、繁體中文、English。其他语言默认英文。切换游戏语言后重新打开奥创中心。商品型号保留英文。
奧創中心 → 設定 → Language。點選即可切換語言。偏好儲存在 BepInEx/config/ROG20/language.txt。
