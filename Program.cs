using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace MotionMediaSaver
{
    public class MainForm : Form
    {
        private TextBox txtUrlInput;
        private Button btnParseDownload;
        private TextBox txtOutputDir;
        private Button btnBrowse;
        private Button btnOpenDir;
        private CheckBox chkMergeLivePhoto;
        private CheckBox chkKeepLiveMp4;
        private CheckBox chkConvertWebpToJpg;
        private Button btnImportClipboard;
        private Button btnCopyScript;
        private Button btnCopyBookmarklet;
        private Label lblStatus;
        private ProgressBar progressBar;
        private TextBox txtLog;
        private HttpListener listener;
        private bool isRunning = true;
        private const int LISTEN_PORT = 18765;
        private const int CDP_PORT = 9333;
        private readonly string appDataDir;
        private readonly string configPath;
        private readonly string browserProfileDir;

        public MainForm()
        {
            appDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "MotionMediaSaver"
            );
            configPath = Path.Combine(appDataDir, "config.txt");
            browserProfileDir = Path.Combine(appDataDir, "browser_profile");
            InitializeUI();
            LoadConfig();
            StartLocalServer();
        }

        private void InitializeUI()
        {
            this.Text = "Motion Media Saver (图片 / 视频 / 实况照片自动合成)";
            this.Size = new Size(780, 620);
            this.MinimumSize = new Size(700, 520);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Microsoft YaHei UI", 9.5f);

            int pad = 16;

            // Link input group
            GroupBox grpLink = new GroupBox
            {
                Text = "粘贴目标链接或分享文案（自动调用 Edge 提取图片 / 视频 / 实况照片）",
                Location = new Point(pad, 12),
                Width = 732,
                Height = 76,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            txtUrlInput = new TextBox
            {
                Location = new Point(14, 30),
                Width = 576,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            txtUrlInput.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    BtnParseDownload_Click(s, EventArgs.Empty);
                }
            };

            btnParseDownload = new Button
            {
                Text = "解析并下载",
                Location = new Point(600, 26),
                Width = 118,
                Height = 32,
                BackColor = Color.FromArgb(254, 44, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnParseDownload.FlatAppearance.BorderSize = 0;
            btnParseDownload.Click += BtnParseDownload_Click;

            grpLink.Controls.Add(txtUrlInput);
            grpLink.Controls.Add(btnParseDownload);

            // Output directory row
            Label lblDir = new Label
            {
                Text = "保存目录：",
                Location = new Point(pad, 103),
                AutoSize = true
            };
            txtOutputDir = new TextBox
            {
                Location = new Point(pad + 78, 100),
                Width = 460,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            btnBrowse = new Button
            {
                Text = "浏览...",
                Location = new Point(pad + 548, 98),
                Width = 82,
                Height = 29,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnBrowse.Click += BtnBrowse_Click;

            btnOpenDir = new Button
            {
                Text = "打开文件夹",
                Location = new Point(pad + 638, 98),
                Width = 94,
                Height = 29,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnOpenDir.Click += BtnOpenDir_Click;

            // Options group
            GroupBox grpOptions = new GroupBox
            {
                Text = "下载与合成选项",
                Location = new Point(pad, 136),
                Width = 732,
                Height = 60,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            chkMergeLivePhoto = new CheckBox
            {
                Text = "动态照片自动合成为安卓实况 JPG (MVIMG_*.jpg)",
                Location = new Point(14, 24),
                AutoSize = true,
                Checked = true
            };
            chkConvertWebpToJpg = new CheckBox
            {
                Text = "静态 WebP 自动转 JPG",
                Location = new Point(358, 24),
                AutoSize = true,
                Checked = true
            };
            chkKeepLiveMp4 = new CheckBox
            {
                Text = "同时保留动态 MP4 原文件",
                Location = new Point(538, 24),
                AutoSize = true,
                Checked = false
            };

            grpOptions.Controls.Add(chkMergeLivePhoto);
            grpOptions.Controls.Add(chkConvertWebpToJpg);
            grpOptions.Controls.Add(chkKeepLiveMp4);

            // Secondary helper buttons
            btnImportClipboard = new Button
            {
                Text = "从剪贴板导入 JSON 下载",
                Location = new Point(pad, 208),
                Width = 188,
                Height = 32,
                BackColor = Color.FromArgb(42, 130, 228),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnImportClipboard.FlatAppearance.BorderSize = 0;
            btnImportClipboard.Click += BtnImportClipboard_Click;

            btnCopyScript = new Button
            {
                Text = "定位用户脚本 (可选)",
                Location = new Point(pad + 200, 208),
                Width = 158,
                Height = 32
            };
            btnCopyScript.Click += BtnCopyScript_Click;

            btnCopyBookmarklet = new Button
            {
                Text = "复制控制台提取代码 (可选)",
                Location = new Point(pad + 370, 208),
                Width = 188,
                Height = 32
            };
            btnCopyBookmarklet.Click += BtnCopyBookmarklet_Click;

            lblStatus = new Label
            {
                Text = "就绪（本地服务端口: " + LISTEN_PORT + "）",
                Location = new Point(pad, 252),
                AutoSize = true,
                ForeColor = Color.FromArgb(24, 128, 56)
            };

            progressBar = new ProgressBar
            {
                Location = new Point(pad, 278),
                Width = 732,
                Height = 18,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            txtLog = new TextBox
            {
                Location = new Point(pad, 306),
                Width = 732,
                Height = 258,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                ReadOnly = true,
                BackColor = Color.FromArgb(248, 249, 251),
                Font = new Font("Consolas", 9.0f),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            this.Controls.Add(grpLink);
            this.Controls.Add(lblDir);
            this.Controls.Add(txtOutputDir);
            this.Controls.Add(btnBrowse);
            this.Controls.Add(btnOpenDir);
            this.Controls.Add(grpOptions);
            this.Controls.Add(btnImportClipboard);
            this.Controls.Add(btnCopyScript);
            this.Controls.Add(btnCopyBookmarklet);
            this.Controls.Add(lblStatus);
            this.Controls.Add(progressBar);
            this.Controls.Add(txtLog);

            this.FormClosing += (s, e) =>
            {
                isRunning = false;
                SaveConfig();
                try { if (listener != null) listener.Stop(); } catch { }
            };

            Log("程序已启动，支持：静态图片、视频、动态照片（自动合成安卓实况 JPG）。");
            Log("直接在上方的输入框粘贴抖音链接或分享文案，点击「解析并下载」即可。");
            Log("（首次使用若弹出登录框，在弹出的 Edge 窗口中登录一次即可记住登录状态）");
            Log("------------------------------------------------------------");
        }

        private void LoadConfig()
        {
            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                "Downloads",
                "MotionMedia"
            );
            try
            {
                if (File.Exists(configPath))
                {
                    string saved = File.ReadAllText(configPath, Encoding.UTF8).Trim();
                    if (!string.IsNullOrEmpty(saved)) defaultDir = saved;
                }
            }
            catch { }
            txtOutputDir.Text = defaultDir;
        }

        private void SaveConfig()
        {
            try
            {
                Directory.CreateDirectory(appDataDir);
                File.WriteAllText(configPath, txtOutputDir.Text.Trim(), Encoding.UTF8);
            }
            catch { }
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "选择下载保存目录";
                if (Directory.Exists(txtOutputDir.Text)) fbd.SelectedPath = txtOutputDir.Text;
                if (fbd.ShowDialog() == DialogResult.OK)
                {
                    txtOutputDir.Text = fbd.SelectedPath;
                    SaveConfig();
                }
            }
        }

        private void BtnOpenDir_Click(object sender, EventArgs e)
        {
            string dir = txtOutputDir.Text.Trim();
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            Process.Start("explorer.exe", dir);
        }

        private void BtnCopyScript_Click(object sender, EventArgs e)
        {
            string scriptPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "browser_helper.user.js");
            Clipboard.SetText(scriptPath);
            Log("已复制用户脚本路径：" + scriptPath);
            if (File.Exists(scriptPath))
            {
                Process.Start("explorer.exe", "/select,\"" + scriptPath + "\"");
            }
        }

        private void BtnCopyBookmarklet_Click(object sender, EventArgs e)
        {
            string snippet = GetConsoleSnippet();
            Clipboard.SetText(snippet);
            Log("已复制控制台提取代码！请在目标页面按 F12 -> Console 粘贴并回车。");
        }

        private void BtnImportClipboard_Click(object sender, EventArgs e)
        {
            try
            {
                if (!Clipboard.ContainsText())
                {
                    MessageBox.Show("剪贴板中没有文本内容。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                string text = Clipboard.GetText().Trim();
                if (!text.StartsWith("{"))
                {
                    MessageBox.Show("剪贴板内容不是有效的 JSON 提取数据。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Task.Run(() => ProcessPayloadJson(text));
            }
            catch (Exception ex)
            {
                Log("读取剪贴板失败: " + ex.Message);
            }
        }

        private void BtnParseDownload_Click(object sender, EventArgs e)
        {
            string raw = txtUrlInput.Text.Trim();
            if (string.IsNullOrEmpty(raw))
            {
                MessageBox.Show("请先粘贴目标链接或包含链接的分享文案。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Match m = Regex.Match(raw, @"https?://[^\s\u4e00-\u9fa5，。！？；：""'<>]+");
            if (!m.Success)
            {
                MessageBox.Show("未在输入中找到有效的 http/https 链接。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string url = m.Value.TrimEnd('/', '.', ',', '!', '?', '。', '，', '！', '？');
            btnParseDownload.Enabled = false;
            Task.Run(() =>
            {
                try
                {
                    string json = ExtractViaBrowserCdp(url);
                    if (!string.IsNullOrEmpty(json))
                    {
                        ProcessPayloadJson(json);
                    }
                }
                catch (Exception ex)
                {
                    SetStatus("提取失败", Color.Crimson);
                    Log("自动提取失败: " + ex.Message);
                }
                finally
                {
                    this.BeginInvoke(new Action(() => btnParseDownload.Enabled = true));
                }
            });
        }

        private string FindBrowserExe()
        {
            string[] candidates = new string[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
            };
            foreach (string c in candidates)
            {
                if (File.Exists(c)) return c;
            }
            return null;
        }

        private bool IsCdpAlive()
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + CDP_PORT + "/json/version");
                req.Timeout = 1000;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    return resp.StatusCode == HttpStatusCode.OK;
                }
            }
            catch { return false; }
        }

        private void EnsureBrowserRunning()
        {
            if (IsCdpAlive()) return;

            string exe = FindBrowserExe();
            if (exe == null) throw new Exception("未找到 Edge 或 Chrome 浏览器。");

            Directory.CreateDirectory(browserProfileDir);
            string args = "--remote-debugging-port=" + CDP_PORT +
                          " --user-data-dir=\"" + browserProfileDir + "\"" +
                          " --no-first-run --no-default-browser-check --window-size=1100,800 about:blank";

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args,
                UseShellExecute = false
            };
            Process.Start(psi);

            for (int i = 0; i < 30; i++)
            {
                Thread.Sleep(500);
                if (IsCdpAlive()) return;
            }
            throw new Exception("等待浏览器调试端口启动超时。");
        }

        private string ExtractViaBrowserCdp(string targetUrl)
        {
            SetStatus("正在启动浏览器并打开目标页面...", Color.FromArgb(42, 130, 228));
            Log("正在打开链接: " + targetUrl);

            EnsureBrowserRunning();

            var serializer = new JavaScriptSerializer { MaxJsonLength = 20 * 1024 * 1024 };
            string encoded = Uri.EscapeDataString(targetUrl);
            string tabJson = "";

            HttpWebRequest newReq = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + CDP_PORT + "/json/new?" + encoded);
            newReq.Method = "PUT";
            newReq.Timeout = 10000;
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)newReq.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    tabJson = sr.ReadToEnd();
                }
            }
            catch
            {
                HttpWebRequest getReq = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + CDP_PORT + "/json/new?" + encoded);
                getReq.Method = "GET";
                getReq.Timeout = 10000;
                using (HttpWebResponse resp = (HttpWebResponse)getReq.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                {
                    tabJson = sr.ReadToEnd();
                }
            }

            var tabDict = serializer.Deserialize<Dictionary<string, object>>(tabJson);
            string wsUrl = GetString(tabDict, "webSocketDebuggerUrl");
            string tabId = GetString(tabDict, "id");
            if (string.IsNullOrEmpty(wsUrl))
                throw new Exception("无法获取浏览器标签页调试地址。");

            Log("页面已打开，等待内容加载（如弹出登录/验证请在浏览器窗口中完成）...");
            SetStatus("正在等待目标页面加载...", Color.FromArgb(42, 130, 228));

            string resultJson = null;
            using (ClientWebSocket ws = new ClientWebSocket())
            {
                ws.ConnectAsync(new Uri(wsUrl), CancellationToken.None).Wait(10000);

                // Wait for page navigation and media elements
                for (int attempt = 0; attempt < 25; attempt++)
                {
                    Thread.Sleep(1500);
                    string readyExpr = "(function(){return JSON.stringify({url:location.href,ready:document.readyState,hasImg:!!document.querySelector('.RFe2KjM2 img.o0KibnKo, img.c1Cfc36v, [data-active-picture-index] img'),hasVid:!!document.querySelector('xg-video-container video source, video.LWLVJYJO source, video source')});})()";
                    string statusVal = CdpEvaluateString(ws, readyExpr, 10 + attempt);
                    if (!string.IsNullOrEmpty(statusVal))
                    {
                        var st = serializer.Deserialize<Dictionary<string, object>>(statusVal);
                        bool hasImg = st.ContainsKey("hasImg") && Convert.ToBoolean(st["hasImg"]);
                        bool hasVid = st.ContainsKey("hasVid") && Convert.ToBoolean(st["hasVid"]);
                        string curUrl = GetString(st, "url");
                        if ((hasImg || hasVid) && curUrl.Contains("douyin.com"))
                        {
                            Log("检测到媒体元素，开始自动提取...");
                            break;
                        }
                    }
                }

                string extractExpr = @"(async function(){
  const sleep = ms => new Promise(r => setTimeout(r, ms));
  const isNote = location.pathname.includes('/note/');
  const idMatch = location.pathname.match(/\/(?:note|video)\/(\d+)/);
  const aweme_id = idMatch ? idMatch[1] : '';
  const title = document.title.replace(/\s*-\s*抖音$/, '').trim();
  const authorEl = document.querySelector('[data-e2e=""user-info-name""], .arnSiSbK');
  const author = authorEl ? authorEl.textContent.trim() : '';
  const items = [];
  if (isNote) {
    const getActive = () => {
      const img = document.querySelector('.RFe2KjM2 img.o0KibnKo, img.c1Cfc36v, [data-active-picture-index] img');
      const vid = document.querySelector('.K5Aw1VvF video.LWLVJYJO, video.LWLVJYJO');
      let vUrl = '';
      if (vid) {
        const s = vid.querySelector('source[src*=""douyinvod""], source[src]');
        vUrl = s ? s.src : (vid.currentSrc || '');
      }
      return { imgUrl: img ? img.src : '', vUrl: vUrl };
    };
    const nextBtn = () => document.querySelector('.xgplayer-icon-right, [data-e2e=""video-switch-next-arrow""], button[aria-label=""下一张""], .dySwiperSlideNext');
    const seen = new Set();
    let stagnant = 0;
    for (let i = 0; i < 30; i++) {
      await sleep(1100);
      let info = getActive();
      if (!info.vUrl) {
        await sleep(600);
        info = getActive();
      }
      const key = info.imgUrl || info.vUrl;
      if (key && !seen.has(key)) {
        seen.add(key);
        stagnant = 0;
        if (info.vUrl && info.imgUrl) {
          items.push({ type: 'live_photo', index: items.length + 1, image_url: info.imgUrl, video_url: info.vUrl });
        } else if (info.imgUrl) {
          items.push({ type: 'image', index: items.length + 1, image_url: info.imgUrl });
        }
      } else {
        stagnant++;
      }
      const nb = nextBtn();
      if (!nb || nb.disabled || stagnant >= 2) break;
      nb.click();
      await sleep(500);
    }
  } else {
    const v = document.querySelector('xg-video-container video, video');
    let vUrl = '';
    if (v) {
      const s = v.querySelector('source[src*=""douyinvod""], source[src]');
      vUrl = s ? s.src : (v.currentSrc || '');
    }
    if (vUrl) items.push({ type: 'video', index: 1, video_url: vUrl });
  }
  return JSON.stringify({ title: title, author: author, aweme_id: aweme_id, items: items });
})()";

                resultJson = CdpEvaluateString(ws, extractExpr, 99, true);
                try { ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None).Wait(2000); } catch { }
            }

            // Close the temporary tab
            if (!string.IsNullOrEmpty(tabId))
            {
                try
                {
                    HttpWebRequest closeReq = (HttpWebRequest)WebRequest.Create("http://127.0.0.1:" + CDP_PORT + "/json/close/" + tabId);
                    closeReq.Timeout = 3000;
                    using (closeReq.GetResponse()) { }
                }
                catch { }
            }

            if (string.IsNullOrEmpty(resultJson))
                throw new Exception("未能从页面提取到媒体链接。请确认作品已加载完成，或尝试登录后重试。");

            return resultJson;
        }

        private string CdpEvaluateString(ClientWebSocket ws, string expression, int id, bool awaitPromise = false)
        {
            var serializer = new JavaScriptSerializer { MaxJsonLength = 20 * 1024 * 1024 };
            var cmd = new Dictionary<string, object>
            {
                { "id", id },
                { "method", "Runtime.evaluate" },
                { "params", new Dictionary<string, object>
                    {
                        { "expression", expression },
                        { "returnByValue", true },
                        { "awaitPromise", awaitPromise }
                    }
                }
            };
            byte[] sendBytes = Encoding.UTF8.GetBytes(serializer.Serialize(cmd));
            ws.SendAsync(new ArraySegment<byte>(sendBytes), WebSocketMessageType.Text, true, CancellationToken.None).Wait(10000);

            byte[] buffer = new byte[65536];
            DateTime deadline = DateTime.UtcNow.AddSeconds(awaitPromise ? 60 : 10);
            while (DateTime.UtcNow < deadline)
            {
                MemoryStream ms = new MemoryStream();
                WebSocketReceiveResult res;
                do
                {
                    res = ws.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None).Result;
                    ms.Write(buffer, 0, res.Count);
                } while (!res.EndOfMessage);

                string text = Encoding.UTF8.GetString(ms.ToArray());
                var msg = serializer.Deserialize<Dictionary<string, object>>(text);
                if (msg != null && msg.ContainsKey("id") && Convert.ToInt32(msg["id"]) == id)
                {
                    if (msg.ContainsKey("result"))
                    {
                        var r1 = msg["result"] as Dictionary<string, object>;
                        if (r1 != null && r1.ContainsKey("result"))
                        {
                            var r2 = r1["result"] as Dictionary<string, object>;
                            if (r2 != null && r2.ContainsKey("value") && r2["value"] != null)
                                return Convert.ToString(r2["value"]);
                        }
                    }
                    return null;
                }
            }
            return null;
        }

        private void StartLocalServer()
        {
            Task.Run(() =>
            {
                try
                {
                    listener = new HttpListener();
                    listener.Prefixes.Add("http://127.0.0.1:" + LISTEN_PORT + "/");
                    listener.Start();

                    while (isRunning && listener.IsListening)
                    {
                        HttpListenerContext ctx = null;
                        try { ctx = listener.GetContext(); }
                        catch { break; }
                        Task.Run(() => HandleHttpRequest(ctx));
                    }
                }
                catch (Exception ex)
                {
                    Log("本地监听端口启动失败（不影响直接粘贴链接使用）: " + ex.Message);
                }
            });
        }

        private void HandleHttpRequest(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            var res = ctx.Response;
            res.AddHeader("Access-Control-Allow-Origin", "*");
            res.AddHeader("Access-Control-Allow-Methods", "GET, POST, OPTIONS");
            res.AddHeader("Access-Control-Allow-Headers", "Content-Type");

            if (req.HttpMethod == "OPTIONS") { res.StatusCode = 204; res.Close(); return; }
            if (req.Url.AbsolutePath == "/ping") { WriteJsonResponse(res, 200, "{\"ok\":true,\"app\":\"DouyinMediaDownloader\"}"); return; }
            if (req.Url.AbsolutePath == "/download" && req.HttpMethod == "POST")
            {
                using (var reader = new StreamReader(req.InputStream, Encoding.UTF8))
                {
                    string body = reader.ReadToEnd();
                    WriteJsonResponse(res, 200, "{\"ok\":true,\"queued\":true}");
                    ProcessPayloadJson(body);
                }
                return;
            }
            WriteJsonResponse(res, 404, "{\"ok\":false,\"error\":\"not_found\"}");
        }

        private void WriteJsonResponse(HttpListenerResponse res, int code, string json)
        {
            try
            {
                byte[] buf = Encoding.UTF8.GetBytes(json);
                res.StatusCode = code;
                res.ContentType = "application/json; charset=utf-8";
                res.ContentLength64 = buf.Length;
                res.OutputStream.Write(buf, 0, buf.Length);
                res.Close();
            }
            catch { }
        }

        private void ProcessPayloadJson(string json)
        {
            try
            {
                var serializer = new JavaScriptSerializer { MaxJsonLength = 20 * 1024 * 1024 };
                var dict = serializer.Deserialize<Dictionary<string, object>>(json);
                if (dict == null || !dict.ContainsKey("items"))
                {
                    Log("无效数据：缺少 items 字段。");
                    return;
                }

                string title = GetString(dict, "title");
                string author = GetString(dict, "author");
                string awemeId = GetString(dict, "aweme_id");
                var rawItems = dict["items"] as ArrayList;
                if (rawItems == null || rawItems.Count == 0)
                {
                    Log("没有检测到可下载的媒体项。");
                    return;
                }

                string baseDir = GetOutputDir();
                string safeFolder = SanitizeFileName(
                    (string.IsNullOrEmpty(author) ? "" : author + "_") +
                    (string.IsNullOrEmpty(title) ? "media" : Shorten(title, 36)) +
                    (string.IsNullOrEmpty(awemeId) ? "" : "_" + awemeId)
                );
                string targetDir = Path.Combine(baseDir, safeFolder);
                Directory.CreateDirectory(targetDir);

                bool mergeLive = GetCheck(chkMergeLivePhoto);
                bool convertWebp = GetCheck(chkConvertWebpToJpg);
                bool keepMp4 = GetCheck(chkKeepLiveMp4);

                Log("开始下载任务：" + safeFolder + " (共 " + rawItems.Count + " 项)");
                SetProgress(0, rawItems.Count);
                SetStatus("正在下载: " + safeFolder, Color.FromArgb(42, 130, 228));

                int done = 0;
                for (int i = 0; i < rawItems.Count; i++)
                {
                    var item = rawItems[i] as Dictionary<string, object>;
                    if (item == null) continue;

                    string type = GetString(item, "type");
                    int idx = i + 1;
                    if (item.ContainsKey("index"))
                    {
                        int parsedIdx;
                        if (int.TryParse(Convert.ToString(item["index"]), out parsedIdx)) idx = parsedIdx;
                    }
                    string imgUrl = GetString(item, "image_url");
                    string vidUrl = GetString(item, "video_url");

                    try
                    {
                        if (type == "live_photo" && !string.IsNullOrEmpty(imgUrl) && !string.IsNullOrEmpty(vidUrl))
                        {
                            string tmpImg = Path.Combine(targetDir, "_tmp_" + idx + ".webp");
                            string tmpJpg = Path.Combine(targetDir, "_tmp_" + idx + ".jpg");
                            string mp4Path = Path.Combine(targetDir, keepMp4 ? ("live_" + idx + ".mp4") : ("_tmp_" + idx + ".mp4"));
                            string outMotion = Path.Combine(targetDir, "MVIMG_" + idx + ".jpg");

                            Log(string.Format("  [{0}/{1}] 下载实况照片素材...", idx, rawItems.Count));
                            DownloadFile(imgUrl, tmpImg);
                            DownloadFile(vidUrl, mp4Path);

                            if (mergeLive)
                            {
                                ConvertWebpToJpeg(tmpImg, tmpJpg);
                                BuildMotionPhoto(tmpJpg, mp4Path, outMotion);
                                Log(string.Format("  [{0}/{1}] 已合成实况照片 -> MVIMG_{0}.jpg", idx, rawItems.Count));
                                SafeDelete(tmpImg);
                                SafeDelete(tmpJpg);
                                if (!keepMp4) SafeDelete(mp4Path);
                            }
                            else
                            {
                                string imgOut = Path.Combine(targetDir, "photo_" + idx + (convertWebp ? ".jpg" : ".webp"));
                                if (convertWebp) { ConvertWebpToJpeg(tmpImg, imgOut); SafeDelete(tmpImg); }
                                else { if (File.Exists(imgOut)) File.Delete(imgOut); File.Move(tmpImg, imgOut); }
                                string finalMp4 = Path.Combine(targetDir, "live_" + idx + ".mp4");
                                if (mp4Path != finalMp4) { if (File.Exists(finalMp4)) File.Delete(finalMp4); File.Move(mp4Path, finalMp4); }
                                Log(string.Format("  [{0}/{1}] 已分别保存图片与 MP4。", idx, rawItems.Count));
                            }
                        }
                        else if (type == "video" && !string.IsNullOrEmpty(vidUrl))
                        {
                            string outMp4 = Path.Combine(targetDir, "video_" + idx + ".mp4");
                            Log(string.Format("  [{0}/{1}] 下载视频...", idx, rawItems.Count));
                            DownloadFile(vidUrl, outMp4);
                            Log(string.Format("  [{0}/{1}] 已保存视频 -> video_{0}.mp4", idx, rawItems.Count));
                        }
                        else if (!string.IsNullOrEmpty(imgUrl))
                        {
                            string tmpImg = Path.Combine(targetDir, "_tmp_" + idx + ".webp");
                            DownloadFile(imgUrl, tmpImg);
                            if (convertWebp)
                            {
                                string outJpg = Path.Combine(targetDir, "photo_" + idx + ".jpg");
                                ConvertWebpToJpeg(tmpImg, outJpg);
                                SafeDelete(tmpImg);
                                Log(string.Format("  [{0}/{1}] 已保存图片 -> photo_{0}.jpg", idx, rawItems.Count));
                            }
                            else
                            {
                                string outWebp = Path.Combine(targetDir, "photo_" + idx + ".webp");
                                if (File.Exists(outWebp)) File.Delete(outWebp);
                                File.Move(tmpImg, outWebp);
                                Log(string.Format("  [{0}/{1}] 已保存图片 -> photo_{0}.webp", idx, rawItems.Count));
                            }
                        }
                    }
                    catch (Exception itemEx)
                    {
                        Log(string.Format("  [{0}/{1}] 下载失败: {2}", idx, rawItems.Count, itemEx.Message));
                    }

                    done++;
                    SetProgress(done, rawItems.Count);
                }

                SetStatus("下载完成：" + safeFolder + " (共 " + done + "/" + rawItems.Count + " 项)", Color.FromArgb(24, 128, 56));
                Log("任务完成！保存位置：" + targetDir);
                Log("------------------------------------------------------------");
            }
            catch (Exception ex)
            {
                SetStatus("解析或下载出错", Color.Crimson);
                Log("任务出错: " + ex.Message);
            }
        }

        private void DownloadFile(string url, string destPath)
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/128.0.0.0 Safari/537.36";
            req.Referer = "https://www.douyin.com/";
            req.Timeout = 30000;
            req.ReadWriteTimeout = 30000;

            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream src = resp.GetResponseStream())
            using (FileStream dst = File.Create(destPath))
            {
                src.CopyTo(dst);
            }
        }

        private void ConvertWebpToJpeg(string inputPath, string outputPath)
        {
            string psIn = inputPath.Replace("'", "''");
            string psDir = Path.GetDirectoryName(outputPath).Replace("'", "''");
            string psOutName = Path.GetFileName(outputPath).Replace("'", "''");

            string script =
                "$ErrorActionPreference='Stop';" +
                "Add-Type -AssemblyName System.Runtime.WindowsRuntime;" +
                "$asTaskG=([System.WindowsRuntimeSystemExtensions].GetMethods()|?{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'})[0];" +
                "$asTaskA=([System.WindowsRuntimeSystemExtensions].GetMethods()|?{$_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction'})[0];" +
                "function Await($t,$rt){$a=$asTaskG.MakeGenericMethod($rt);$n=$a.Invoke($null,@($t));$n.Wait(-1)|Out-Null;$n.Result};" +
                "$null=[Windows.Storage.StorageFile,Windows.Storage,ContentType=WindowsRuntime];" +
                "$null=[Windows.Graphics.Imaging.BitmapDecoder,Windows.Graphics.Imaging,ContentType=WindowsRuntime];" +
                "$null=[Windows.Graphics.Imaging.BitmapEncoder,Windows.Graphics.Imaging,ContentType=WindowsRuntime];" +
                "$inF=Await ([Windows.Storage.StorageFile]::GetFileFromPathAsync('" + psIn + "')) ([Windows.Storage.StorageFile]);" +
                "$inS=Await ($inF.OpenAsync([Windows.Storage.FileAccessMode]::Read)) ([Windows.Storage.Streams.IRandomAccessStream]);" +
                "$dec=Await ([Windows.Graphics.Imaging.BitmapDecoder]::CreateAsync($inS)) ([Windows.Graphics.Imaging.BitmapDecoder]);" +
                "$sb=Await ($dec.GetSoftwareBitmapAsync()) ([Windows.Graphics.Imaging.SoftwareBitmap]);" +
                "$fol=Await ([Windows.Storage.StorageFolder]::GetFolderFromPathAsync('" + psDir + "')) ([Windows.Storage.StorageFolder]);" +
                "$outF=Await ($fol.CreateFileAsync('" + psOutName + "',[Windows.Storage.CreationCollisionOption]::ReplaceExisting)) ([Windows.Storage.StorageFile]);" +
                "$outS=Await ($outF.OpenAsync([Windows.Storage.FileAccessMode]::ReadWrite)) ([Windows.Storage.Streams.IRandomAccessStream]);" +
                "$enc=Await ([Windows.Graphics.Imaging.BitmapEncoder]::CreateAsync([Windows.Graphics.Imaging.BitmapEncoder]::JpegEncoderId,$outS)) ([Windows.Graphics.Imaging.BitmapEncoder]);" +
                "$enc.SetSoftwareBitmap($sb);" +
                "$asTaskA.Invoke($null,@($enc.FlushAsync())).Wait(-1)|Out-Null;" +
                "$outS.Dispose();$inS.Dispose();";

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"" + script.Replace("\"", "\\\"") + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardError = true,
                RedirectStandardOutput = true
            };

            using (Process p = Process.Start(psi))
            {
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit(30000);
                if (p.ExitCode != 0 || !File.Exists(outputPath) || new FileInfo(outputPath).Length == 0)
                {
                    throw new Exception("WebP 转 JPG 失败: " + err.Trim());
                }
            }
        }

        private void BuildMotionPhoto(string jpgPath, string mp4Path, string outPath)
        {
            byte[] jpgBytes = File.ReadAllBytes(jpgPath);
            byte[] mp4Bytes = File.ReadAllBytes(mp4Path);
            if (jpgBytes.Length < 2 || jpgBytes[0] != 0xFF || jpgBytes[1] != 0xD8)
                throw new Exception("封面 JPEG 文件头无效。");

            int mp4Len = mp4Bytes.Length;
            string xmpXml =
                "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\" x:xmptk=\"Adobe XMP Core 5.1.0-jc003\">\n" +
                "  <rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\">\n" +
                "    <rdf:Description rdf:about=\"\"\n" +
                "      xmlns:GCamera=\"http://ns.google.com/photos/1.0/camera/\"\n" +
                "      xmlns:Container=\"http://ns.google.com/photos/1.0/container/\"\n" +
                "      xmlns:Item=\"http://ns.google.com/photos/1.0/container/item/\"\n" +
                "      GCamera:MotionPhoto=\"1\"\n" +
                "      GCamera:MotionPhotoVersion=\"1\"\n" +
                "      GCamera:MotionPhotoPresentationTimestampUs=\"0\"\n" +
                "      GCamera:MicroVideo=\"1\"\n" +
                "      GCamera:MicroVideoVersion=\"1\"\n" +
                "      GCamera:MicroVideoOffset=\"" + mp4Len + "\"\n" +
                "      GCamera:MicroVideoPresentationTimestampUs=\"0\">\n" +
                "      <Container:Directory>\n" +
                "        <rdf:Seq>\n" +
                "          <rdf:li rdf:parseType=\"Resource\">\n" +
                "            <Container:Item Item:Mime=\"image/jpeg\" Item:Semantic=\"Primary\" Item:Length=\"0\" Item:Padding=\"0\"/>\n" +
                "          </rdf:li>\n" +
                "          <rdf:li rdf:parseType=\"Resource\">\n" +
                "            <Container:Item Item:Mime=\"video/mp4\" Item:Semantic=\"MotionPhoto\" Item:Length=\"" + mp4Len + "\" Item:Padding=\"0\"/>\n" +
                "          </rdf:li>\n" +
                "        </rdf:Seq>\n" +
                "      </Container:Directory>\n" +
                "    </rdf:Description>\n" +
                "  </rdf:RDF>\n" +
                "</x:xmpmeta>";

            byte[] xmpHeader = Encoding.ASCII.GetBytes("http://ns.adobe.com/xap/1.0/\0");
            byte[] xmpBody = Encoding.UTF8.GetBytes(xmpXml);
            int segLen = 2 + xmpHeader.Length + xmpBody.Length;
            byte[] app1 = new byte[2 + segLen];
            app1[0] = 0xFF;
            app1[1] = 0xE1;
            app1[2] = (byte)((segLen >> 8) & 0xFF);
            app1[3] = (byte)(segLen & 0xFF);
            Array.Copy(xmpHeader, 0, app1, 4, xmpHeader.Length);
            Array.Copy(xmpBody, 0, app1, 4 + xmpHeader.Length, xmpBody.Length);

            using (FileStream fs = File.Create(outPath))
            {
                fs.Write(jpgBytes, 0, 2);
                fs.Write(app1, 0, app1.Length);
                fs.Write(jpgBytes, 2, jpgBytes.Length - 2);
                fs.Write(mp4Bytes, 0, mp4Bytes.Length);
            }
        }

        private string GetConsoleSnippet()
        {
            return @"(async()=>{const sleep=ms=>new Promise(r=>setTimeout(r,ms));const isNote=location.pathname.includes('/note/');const id=(location.pathname.match(/\/(?:note|video)\/(\d+)/)||[])[1]||'';const title=document.title.replace(/\s*-\s*抖音$/,'').trim();const author=(document.querySelector('[data-e2e=""user-info-name""], .arnSiSbK')?.textContent||'').trim();const items=[];if(isNote){const nextBtn=()=>document.querySelector('.xgplayer-icon-right, [data-e2e=""video-switch-next-arrow""], button[aria-label=""下一张""], .dySwiperSlideNext');const getActive=()=>{const img=document.querySelector('.RFe2KjM2 img.o0KibnKo, img.c1Cfc36v, [data-active-picture-index] img');const vid=document.querySelector('.K5Aw1VvF video.LWLVJYJO, video.LWLVJYJO');let vUrl='';if(vid){const s=vid.querySelector('source[src*=""douyinvod""], source[src]');vUrl=s?s.src:(vid.currentSrc||'');}return {imgUrl:img?img.src:'',vUrl};};const seen=new Set();for(let i=0;i<30;i++){await sleep(900);const {imgUrl,vUrl}=getActive();const key=imgUrl||vUrl;if(key&&!seen.has(key)){seen.add(key);items.push(vUrl?{type:'live_photo',index:items.length+1,image_url:imgUrl,video_url:vUrl}:{type:'image',index:items.length+1,image_url:imgUrl});}const nb=nextBtn();if(!nb||nb.disabled)break;nb.click();await sleep(500);}}else{const v=document.querySelector('xg-video-container video, video');let vUrl='';if(v){const s=v.querySelector('source[src*=""douyinvod""], source[src]');vUrl=s?s.src:(v.currentSrc||'');}if(vUrl)items.push({type:'video',index:1,video_url:vUrl});}const payload={title,author,aweme_id:id,items};const json=JSON.stringify(payload);try{await navigator.clipboard.writeText(json);console.log('已复制到剪贴板，共 '+items.length+' 项，请在下载器点击「从剪贴板导入 JSON 下载」');}catch(e){copy(json);console.log('已通过 copy() 复制到剪贴板，共 '+items.length+' 项');}})();";
        }

        private string GetOutputDir()
        {
            if (this.InvokeRequired) return (string)this.Invoke(new Func<string>(GetOutputDir));
            return txtOutputDir.Text.Trim();
        }

        private bool GetCheck(CheckBox chk)
        {
            if (this.InvokeRequired) return (bool)this.Invoke(new Func<bool>(() => chk.Checked));
            return chk.Checked;
        }

        private void SetStatus(string text, Color color)
        {
            if (this.InvokeRequired) { this.BeginInvoke(new Action(() => SetStatus(text, color))); return; }
            lblStatus.Text = text;
            lblStatus.ForeColor = color;
        }

        private void SetProgress(int value, int max)
        {
            if (this.InvokeRequired) { this.BeginInvoke(new Action(() => SetProgress(value, max))); return; }
            progressBar.Maximum = Math.Max(1, max);
            progressBar.Value = Math.Min(Math.Max(0, value), progressBar.Maximum);
        }

        private void Log(string msg)
        {
            if (this.InvokeRequired) { this.BeginInvoke(new Action(() => Log(msg))); return; }
            txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg + Environment.NewLine);
        }

        private static string GetString(Dictionary<string, object> dict, string key)
        {
            if (!dict.ContainsKey(key) || dict[key] == null) return "";
            return Convert.ToString(dict[key]);
        }

        private static string Shorten(string s, int max)
        {
            if (s.Length <= max) return s;
            return s.Substring(0, max);
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            name = Regex.Replace(name, @"\s+", " ").Trim();
            return string.IsNullOrEmpty(name) ? "motion_media" : name;
        }

        private static void SafeDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
