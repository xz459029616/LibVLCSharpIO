using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace LibVLCSharpLg.common
{
    /// <summary>操作说明中的一个小节</summary>
    public class HelpBlock
    {
        public string Heading { get; set; }
        public List<string> Lines { get; set; } = new List<string>();
    }

    /// <summary>操作说明中的一个页签</summary>
    public class HelpSection
    {
        public string Key { get; set; }
        public string Title { get; set; }
        public List<HelpBlock> Blocks { get; set; } = new List<HelpBlock>();
    }

    /// <summary>
    /// 操作说明数据源与统一入口：供设置窗口、中控平台右上角的问号按钮调用
    /// </summary>
    public static class OperationHelp
    {
        private static HelpWindow _activeWindow;

        public static List<HelpSection> Sections
        {
            get { return BuildSections(); }
        }

        /// <summary>打开操作说明；sectionKey 可为 quick / settings / ptz / faq</summary>
        public static void Show(string sectionKey = null, Window owner = null)
        {
            if (_activeWindow != null && _activeWindow.IsLoaded)
            {
                _activeWindow.SelectSection(sectionKey);
                _activeWindow.Activate();
                return;
            }

            var window = new HelpWindow(sectionKey);
            try
            {
                var projectName = VideoSettings.Load().ProjectName;
                if (!string.IsNullOrWhiteSpace(projectName))
                {
                    window.Title = "操作说明 · " + projectName;
                }
            }
            catch { }
            if (owner != null)
            {
                window.Owner = owner;
                window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            }
            else
            {
                window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            }
            window.Closed += (s, e) => _activeWindow = null;
            _activeWindow = window;
            window.Show();
        }

        /// <summary>自测用：校验说明内容完整、覆盖全部常用操作</summary>
        public static bool ValidateContent()
        {
            var sections = Sections;
            if (sections.Count < 4) return false;
            var requiredKeys = new[] { "quick", "settings", "ptz", "faq" };
            if (requiredKeys.Any(k => !sections.Any(s => s.Key == k))) return false;
            foreach (var section in sections)
            {
                if (string.IsNullOrWhiteSpace(section.Title)) return false;
                if (section.Blocks.Count == 0) return false;
                if (section.Blocks.Any(b => b.Lines == null || b.Lines.Count == 0 ||
                    b.Lines.Any(l => string.IsNullOrWhiteSpace(l)))) return false;
            }
            var allText = string.Join("\n", sections.SelectMany(s => s.Blocks).SelectMany(b => b.Lines));
            var keywords = new[]
            {
                "操作说明", "设置", "设备名称", "地址", "宫格", "应用", "测试视频",
                "中控平台", "大华", "海康", "确认球机", "撤回重选", "授权登录", "撤回授权",
                "开始预览", "断网", "下次打开", "项目名称", "Tab 页面数量", "登录密码", "Stock@2026"
            };
            return keywords.All(k => allText.Contains(k));
        }

        private static List<HelpSection> BuildSections()
        {
            return new List<HelpSection>
            {
                new HelpSection
                {
                    Key = "quick",
                    Title = "第一次使用",
                    Blocks = new List<HelpBlock>
                    {
                        new HelpBlock
                        {
                            Heading = "一、打开软件后看到什么",
                            Lines = new List<string>
                            {
                                "1. 打开软件，会自动显示上次看的那个大机画面；第一次使用默认是一个大画面加 12 个小画面，一共 13 格。",
                                "2. 每个画面都会自动铺满自己的小格子，不用手动调；画面只留一点点边框。",
                                "3. 大机往前往后走时，最后两格会自动切换成当前位置的摄像头画面，不用自己换。",
                                "4. 如果某一路摄像头断网，只有那一格暂时显示没信号，其他画面照常播放，网络好了它自己会连回来。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "二、右上角几个按钮是干什么的",
                            Lines = new List<string>
                            {
                                "设置：先输入登录密码（默认 Stock@2026，由维护人员在 App.config 中修改）才能进去；可改项目名称、大机页面名称和数量、摄像头名称、画面地址、画面排布，改完点「应用」立刻生效，下次打开还是这样。",
                                "中控平台：用来转动球机摄像头、把画面拉近拉远。",
                                "缩小窗口：临时把软件缩小，方便看电脑上的其他东西；再点一次可恢复原来大小。",
                                "设置窗口和中控平台右上角各有一个「?」，点开就能看到对应的操作说明，忘了怎么操作随时看，新同事也能照着一步步试。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "三、新人上手按这个顺序做",
                            Lines = new List<string>
                            {
                                "第 1 步：点「设置」，核对每个摄像头的名称和地址有没有填对、对得上；现场摄像头还没接好时，可以先点「当前 Tab 填入本地测试视频」看画面效果。",
                                "第 2 步：选好画面排布（默认 13 格，也可以选 9 格、16 格等常见排法），需要最后两格跟位置自动切换就把对应选项勾上。",
                                "第 3 步：点右下角「应用」保存，关掉再打开软件，刚才的设置都还在。",
                                "第 4 步：要转动球机时点「中控平台」，选出球机、选好品牌、填好登录信息，就可以预览和转动了。"
                            }
                        }
                    }
                },
                new HelpSection
                {
                    Key = "settings",
                    Title = "画面设置",
                    Blocks = new List<HelpBlock>
                    {
                        new HelpBlock
                        {
                            Heading = "一、改软件名称、大机页面名称和页面数量",
                            Lines = new List<string>
                            {
                                "1. 点主界面右上角「设置」时，会先弹窗要求输入登录密码（默认 Stock@2026）；密码不对进不去，防止别人误改配置。需要换密码时，由维护人员改程序目录下的 App.config 里 VideoSettingsPassword 这一项，保存后登录密码立刻跟着变。",
                                "2. 「项目名称」填大屏幕左上角显示的名称（默认「涟钢料场视频监控」），改完点「应用」后主界面标题马上变成新名称，以后一直用这个名称。",
                                "3. 「当前 Tab 名称」是先在上边选中某台大机，再在右边填新名字（例如改成现场习惯叫法），点「修改名称」或最后点「应用」即可，下次打开还是这个名字。",
                                "4. 「Tab 页面数量」填需要几台大机画面（比如 4、6、8 台，最多 32 台），点「生成 Tab 页面」就会按数量自动生成对应页面；原来已经填好的名称和摄像头地址都会保留，新增的页面只需再填对应流媒体地址即可直接用。点「应用」后一直按这个数量打开，要增减再回来改。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "二、怎么填摄像头名称和地址",
                            Lines = new List<string>
                            {
                                "1. 先在上方「选择 Tab」选中要配置的那台大机，每台大机的摄像头分开填，互不影响。",
                                "2. 左边表格一行就是一个画面格子：序号不用管，第二列填摄像头名称（比如「2号司机室」），第三列填这个摄像头的地址，名称和地址要一行对一行，别填串行。",
                                "3. 打开中控平台时看到的摄像头名字，就是这里填的名称，建议用现场大家熟悉叫法；名字不填也没关系，软件会自动起一个。",
                                "4. 换到新项目时，把新项目的摄像头名称和地址在这里逐条改好并点「应用」，以后打开就默认用新项目，不用再找人改程序。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "三、选画面排布和开机先看哪台大机",
                            Lines = new List<string>
                            {
                                "「默认启动 Tab」选开机后先看哪台大机；点「设为当前 Tab」就把现在正在看的这台记成默认。",
                                "「宫格布局」可以选默认 13 格，也可以选常见的 4、6、8、9、12、16、25 格；想自己排就选自定义，填行数、列数和大画面占几格。",
                                "换排布不用重新填地址，原来填好的都留着，可以放心来回切换比较哪种好看。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "四、让最后两格跟着大机位置自动换画面",
                            Lines = new List<string>
                            {
                                "1. 想让最后两格随大机走行位置自动换摄像头，就勾上「最后 2 路启用分段动态流」；不勾就固定显示左边表格里填的地址。",
                                "2. 填「总长度」（比如料场 500 米）和「每段长度」（比如每段 100 米），点「按长度生成分段」，软件会自动分成 0~100 米、100~200 米……；想自己加段就点「添加分段」。",
                                "3. 每一段填 1 号、2 号两个摄像头的地址和名称；大机走到哪一段，最后两格就显示那一段的两个画面，中控平台里也会同步带出这两个摄像头。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "五、画面卡怎么办、没摄像头怎么先练手",
                            Lines = new List<string>
                            {
                                "网络不好画面卡顿时，可以勾上「RTSP over TCP」，把「网络缓存」的数值调大一点；电脑支持时也可以勾「启用硬件解码」。拿不准就保持默认，让维护人员帮调。",
                                "现场还没接好摄像头、或者想先熟悉操作：点「当前 Tab 填入本地测试视频」或「全部 Tab 填入本地测试视频」，不用联网也能看到画面效果；练完点「恢复现场默认地址」还原。",
                                "改完必须点右下角「应用」，画面会马上更新并记住这次的设置，下次打开软件还是这样。"
                            }
                        }
                    }
                },
                new HelpSection
                {
                    Key = "ptz",
                    Title = "中控平台（转球机）",
                    Blocks = new List<HelpBlock>
                    {
                        new HelpBlock
                        {
                            Heading = "一、里面的摄像头是哪里来的",
                            Lines = new List<string>
                            {
                                "中控平台的摄像头名单不是写死的，是从「设置」里当前这台大机填写的名称和地址自动带出来的，不用另外再录一遍。",
                                "切换大机后再点「中控平台」，就只显示那台大机对应的摄像头，不会混在一起。",
                                "表格里能看：是否选为球机、设备名称、通道、品牌、地址、来源；摄像头多的时候可以上下滚动查看。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "二、第一次进来怎么挑球机",
                            Lines = new List<string>
                            {
                                "1. 只有能上下左右转动的球机才需要勾选，普通固定不动的摄像头不用勾。",
                                "2. 勾好后在每行「厂商」列选品牌：「大华」或「海康威视」。现场可以全是大华、全是海康，也可以两种混着用，一台一台选就行。",
                                "3. 点「确认球机」保存。以后再打开中控平台，就只显示这次勾过的球机，找起来更快。",
                                "4. 以后想增加球机或重新挑，点「撤回重选」，全部摄像头会重新出现，勾好再点「确认球机」。每台大机各自记各自的，互不影响。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "三、第一次登录怎么填，以后怎么用",
                            Lines = new List<string>
                            {
                                "1. 操作球机前要先登录：填设备 IP、端口、用户账号、用户密码，点「授权登录」。这些信息一般由维护人员提供。",
                                "2. 登录成功后点「确认授权信息」，这些信息会被记住并锁起来，下次打开软件会自动带出来，直接点「授权登录」就能用，不用每次重填。",
                                "3. 如果以后换了密码或设备，先点「撤回授权」解锁，重新填好后点「确认授权信息」保存，下次打开也会自动带出新的信息。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "四、怎么看画面、怎么转球机",
                            Lines = new List<string>
                            {
                                "1. 在「选择球机」下拉框或下面表格里点要操作的球机，软件会按这台球机的品牌自动切换并登录；如果刚才正在看画面，会自动接着看，不用重新点。",
                                "2. 选好码流后点「开始预览」，就能看到这台球机的实时画面。",
                                "3. 用右侧的上、下、左、右和四个斜方向按钮转动球机；「+ / −」用来拉近、拉远画面以及调清楚、调亮暗；「步长」调转动快慢。按住按钮会一直动，松开就停；看完点「停止预览」。",
                                "4. 「新增球机」可临时添加设置表里没有的球机（要选品牌），「删除自定义球机」可以把临时加的删掉。",
                                "5. 如果选中某台球机时提示缺少对应品牌的控制组件，说明这台电脑还没装那个品牌的控制程序；不影响主画面和其他球机，联系维护人员安装一下即可。"
                            }
                        }
                    }
                },
                new HelpSection
                {
                    Key = "faq",
                    Title = "常见问题",
                    Blocks = new List<HelpBlock>
                    {
                        new HelpBlock
                        {
                            Heading = "一、画面问题",
                            Lines = new List<string>
                            {
                                "问：某个小格子没铺满、旁边有黑边？答：正常情况下每个画面都会铺满自己的格子；如果只有某一路不对，先核对「设置」里这一路地址有没有填错、摄像头本身是否正常。",
                                "问：有一路断网了，其他画面会跟着黑掉吗？答：不会，只有那一格暂时没信号，网络恢复后会自己连回来，其他画面一直正常播放。",
                                "问：画面有点卡怎么办？答：在「设置」里勾上「RTSP over TCP」，把网络缓存调大一点；也可以先少开几路画面对比一下，还卡就让维护人员检查网络。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "二、设置和中控平台问题",
                            Lines = new List<string>
                            {
                                "问：设置改了没反应？答：一定要点设置窗口右下角的「应用」；如果旧的程序还开着没关，先关掉再重新打开软件。",
                                "问：换到新项目打开还是旧地址？答：在「设置」里逐条改成新项目的名称和地址并点「应用」，下次打开就是新项目的画面；整批更换可请维护人员统一处理。",
                                "问：中控平台看不到某台摄像头？答：先看「设置」里这台大机有没有填它，再确认在中控平台点过「确认球机」；想重新选就点「撤回重选」。",
                                "问：点「设置」提示密码不对？答：默认密码是 Stock@2026；如果维护人员改过 App.config 中的登录密码，请使用改后的密码，或联系维护人员确认。"
                            }
                        },
                        new HelpBlock
                        {
                            Heading = "三、日常使用与维护",
                            Lines = new List<string>
                            {
                                "软件运行时会自动记录运行日志，日志满了会自己归档清理，不需要人工管，可以长期开着显示。",
                                "需要检查软件各项功能是否正常时，由维护人员执行自带的自检，全部通过即可；操作人员不用做这一步。"
                            }
                        }
                    }
                }
            };
        }
    }
}
