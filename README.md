# 元素回廊

此目录是独立 Git 仓库，远程地址：https://github.com/MaiXiang-LuoYu/ElementCorridor

## 修改与上传

1. 修改本目录中的 `元素回廊demo.html`（用浏览器打开可试玩）。上一级目录的同名文件是原始副本，修改它不会自动同步到本仓库。
2. 双击 `上传更新.cmd`，或运行 `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\上传更新.ps1`。
3. 脚本提交本目录改动、生成 `dist/ElementCorridor.zip`，然后推送到 GitHub。首次使用可能需要按 Git 的提示登录 GitHub。
4. 每次推送到 main 后，GitHub Actions 自动打包，并在 https://github.com/MaiXiang-LuoYu/ElementCorridor/releases 发布该次提交的 ZIP。可在 Actions 页面查看进度与错误。

保存文件本身不会触发上传；运行脚本才会提交和推送。也可以手动 git add、git commit、git push，推送后同样自动发布 ZIP。

ZIP 仅包含 Git 已提交的项目文件，排除 Git 配置、上传脚本、说明及生成的 dist 目录。新增资源文件会随下一次提交加入打包。提交前请确认目录中没有密码、令牌等私密内容。

如果推送失败，本地提交和 ZIP 会保留；修复网络或登录后重新运行脚本即可。不使用强制推送；如远程已有其他提交，需要先合并历史。
