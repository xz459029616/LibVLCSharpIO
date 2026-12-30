using NLog;
using StockYard.common;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LibVLCSharpLg.common
{
    public class CameraSchedulerService
    {
        private readonly List<CameraInfo> _allCameras;
        private readonly Dictionary<string, string> _tagAddressReclaimerDqWzList;
        private readonly Dictionary<string, string> _tagAddressReclaimerDqJdList;
        private readonly Dictionary<string, CameraRangeStatus> _machineRangeStatus;

        public OpcClient opcClient;
        private OpcClient opcClientD2;
        private OpcClient opcClientD3;
        private OpcClient opcClientD4;
        private OpcClient opcClientD5;

        public string opcUrl;

        /// <summary>最近一次成功读取到的大机走行位置（米），供分段动态流解析使用；未获取时为 -1</summary>
        public double LastPositionMeters { get; private set; } = -1;

        /// <summary>摄像头清单不再写死在程序内，统一由设置中的流媒体信息动态提供</summary>
        public IReadOnlyList<CameraInfo> AllCameras { get { return _allCameras; } }

        private string opcUrlD2;
        private string opcUrlD3;
        private string opcUrlD4;
        private string opcUrlD5;

        private static Logger logger = LogManager.GetCurrentClassLogger();
        private static DateTime _lastStatusWarn = DateTime.MinValue;

        private static void WarnStatusThrottled(string message)
        {
            // 长稳运行：Redis 离线时避免每 8 秒写一条告警刷满日志磁盘
            if ((DateTime.UtcNow - _lastStatusWarn).TotalSeconds >= 60)
            {
                _lastStatusWarn = DateTime.UtcNow;
                logger.Warn(message);
            }
        }
        public CameraSchedulerService()
        {
            _allCameras = new List<CameraInfo>();
            _machineRangeStatus = new Dictionary<string, CameraRangeStatus>();

            this.opcUrl = ConfigurationManager.AppSettings["Electric"] ?? "";
            this.opcUrlD2 = ConfigurationManager.AppSettings["MoveStacker2"]?.ToString() ?? "";
            this.opcUrlD3 = ConfigurationManager.AppSettings["MoveStacker3"]?.ToString() ?? "";
            this.opcUrlD4 = ConfigurationManager.AppSettings["MoveStacker4"]?.ToString() ?? "";
            this.opcUrlD5 = ConfigurationManager.AppSettings["MoveStacker5"]?.ToString() ?? "";

            this.opcClientD2 = new OpcClient(this.opcUrlD2);
            this.opcClientD3 = new OpcClient(this.opcUrlD3);
            this.opcClientD4 = new OpcClient(this.opcUrlD4);
            this.opcClientD5 = new OpcClient(this.opcUrlD5);

            _tagAddressReclaimerDqWzList = new Dictionary<string, string>
            {
                { "2", "dldqlj2DqZxWz" },
                { "3", "dldqlj3DqZxWz" },
                { "4", "dldqlj4DqZxWz" },
                { "5", "dldqlj5DqZxWz" }
            };

            _tagAddressReclaimerDqJdList = new Dictionary<string, string>
            {
                { "2", "dldqlj2DqHzJd" },
                { "3", "dldqlj3DqHzJd" },
                { "4", "dldqlj4DqHzJd" },
                { "5", "dldqlj5DqHzJd" }
            };
        }

        /// <summary>
        /// 获取最优摄像头（带业务判断）
        /// </summary>
        public Task<List<CameraInfo>> GetOptimalCamerasAsync(string machineId, bool forceUpdate = false)
        {
            try
            {
                // 获取大机当前位置和角度
                var status = GetCurrentReclaimerStatusAsync(machineId);

                if (status == null || !status.IsValid())
                {
                    WarnStatusThrottled($"无法获取大机{machineId}的状态");
                    return Task.FromResult(new List<CameraInfo>());
                }

                LastPositionMeters = status.CurrentPosition;

                // 检查是否需要更新
                if (!forceUpdate && !NeedsCameraUpdate(machineId, status.CurrentPosition))
                {
                    logger.Debug($"大机{machineId}仍在原区间范围内({status.CurrentPosition})，跳过摄像头更新");
                    return Task.FromResult<List<CameraInfo>>(null); // 返回null表示不需要更新
                }

                // 获取适用于该大机的摄像头
                //更改业务逻辑，五号机调取3号机的摄像头 反之，3号机调取5号机的摄像头 
                //4号机调取2号机摄像头，2号机调取4号机的摄像头
                string TempMachineNo = string.Empty;
                if (machineId == "5")
                {
                    TempMachineNo = "3";
                }
               else if (machineId == "4")
                {
                    TempMachineNo = "2";
                }
                else if (machineId == "3")
                {
                    TempMachineNo = "5";
                }
                else if (machineId == "2")
                {
                    TempMachineNo = "4";
                }
                var suitableCameras = _allCameras
                    .Where(c => c.CoveredMachines.Contains(TempMachineNo))
                    .ToList();

                var optimalCameras = SelectOptimalCameras(suitableCameras, status.CurrentPosition);

                // 更新大机范围状态
                UpdateMachineRangeStatus(machineId, status.CurrentPosition, optimalCameras);

                return Task.FromResult(optimalCameras);
            }
            catch (Exception ex)
            {
                logger.Error($"获取最优摄像头失败: {ex.Message}");
                return Task.FromResult(new List<CameraInfo>());
            }
        }

        /// <summary>
        /// 判断是否需要更新摄像头
        /// </summary>
        private bool NeedsCameraUpdate(string machineId, double currentPosition)
        {
            // 如果没有历史记录，需要更新
            if (!_machineRangeStatus.ContainsKey(machineId))
                return true;

            var currentStatus = _machineRangeStatus[machineId];

            // 检查位置是否仍在相同区间范围内
            if (currentStatus.IsInSameRange(currentPosition))
            {
                // 检查时间间隔，如果超过一定时间也需要更新（用于心跳检测）
                var timeSinceLastUpdate = DateTime.Now - currentStatus.LastUpdateTime;
                if (timeSinceLastUpdate.TotalMinutes > 30)
                {
                    // 超过30分钟，强制更新一次（用于状态刷新）
                    return true;
                }

                return false;
            }

            return true;
        }

        /// <summary>
        /// 更新大机范围状态
        /// </summary>
        private void UpdateMachineRangeStatus(string machineId, double position, List<CameraInfo> optimalCameras)
        {
            if (optimalCameras == null || optimalCameras.Count == 0)
                return;

            // 计算当前范围
            var currentRange = CalculateCurrentRange(optimalCameras);

            if (_machineRangeStatus.ContainsKey(machineId))
            {
                _machineRangeStatus[machineId].Update(position, optimalCameras);
            }
            else
            {
                _machineRangeStatus[machineId] = new CameraRangeStatus
                {
                    MachineId = machineId,
                    CurrentPosition = position,
                    CurrentRange = currentRange,
                    LastUpdateTime = DateTime.Now
                };
            }
        }

        /// <summary>
        /// 计算当前位置所属的摄像头范围
        /// </summary>
        private (double Start, double End) CalculateCurrentRange(List<CameraInfo> optimalCameras)
        {
            if (optimalCameras == null || optimalCameras.Count == 0)
                return (0, 0);

            // 取两个摄像头范围的交集
            var ranges = optimalCameras.Select(c => c.ParseDistanceRange()).ToList();

            double rangeStart = ranges.Max(r => r.Start);
            double rangeEnd = ranges.Min(r => r.End);

            // 如果没有交集，取第一个摄像头的范围
            if (rangeStart > rangeEnd)
            {
                var firstRange = ranges.First();
                return (firstRange.Start, firstRange.End);
            }

            return (rangeStart, rangeEnd);
        }

        /// <summary>
        /// 涵盖距离的区间范围的评分算法
        /// </summary>
        /// <param name="cameras"></param>
        /// <param name="position"></param>
        /// <returns></returns>
        private List<CameraInfo> SelectOptimalCameras(List<CameraInfo> cameras, double position)
        {
            if (cameras == null || cameras.Count == 0)
                return new List<CameraInfo>();

            // 首先过滤出覆盖当前位置的摄像头
            var coveringCameras = cameras.Where(c => c.CoversPosition(position)).ToList();

            if (coveringCameras.Count > 0)
            {
                // 如果有摄像头直接覆盖当前位置，只从这些摄像头中选择
                cameras = coveringCameras;
            }

            var scoredCameras = cameras.Select(camera =>
            {
                var range = camera.ParseDistanceRange();
                var rangeWidth = range.End - range.Start;

                if (rangeWidth <= 0)
                    rangeWidth = 1;

                // 计算距离分数：基于当前位置到范围中心点的距离
                var center = (range.Start + range.End) / 2;
                var distanceToCenter = Math.Abs(position - center);

                // 归一化距离分数：距离越近分数越高
                double distanceScore;
                if (distanceToCenter <= rangeWidth / 2)
                {
                    // 在范围内或靠近范围
                    distanceScore = 1.0 - (distanceToCenter / (rangeWidth / 2));
                }
                else
                {
                    // 在范围外，分数较低
                    distanceScore = 0.5 * (1.0 - (distanceToCenter - rangeWidth / 2) / (rangeWidth));
                    distanceScore = Math.Max(0.1, distanceScore); // 设置最低分数
                }

                // 范围匹配分数：是否直接覆盖当前位置
                double rangeMatchScore = camera.CoversPosition(position) ? 1.0 : 0.2;

                // 范围宽度分数：范围越窄，监控越精确，分数越高
                double coverageScore = 1.0 - (rangeWidth / 500.0);

                // 综合评分：优先考虑直接覆盖，其次考虑距离，最后考虑范围宽度
                double totalScore = rangeMatchScore * 0.6 + distanceScore * 0.3 + coverageScore * 0.1;

                return new { Camera = camera, Score = totalScore, Range = range };
            })
            .OrderByDescending(c => c.Score)
            .ThenBy(c => Math.Abs(position - (c.Range.Start + c.Range.End) / 2)) // 距离作为第二排序条件
            .Select(c => c.Camera)
            .Take(2)
            .ToList();

            return scoredCameras;
        }

        private ReclaimerStatus GetCurrentReclaimerStatusAsync(string machineId)
        {
            try
            {
                var positionValue = string.Empty;
                var angleValue = string.Empty;

                string positionKey = "";
                if (_tagAddressReclaimerDqWzList.ContainsKey(machineId))
                {
                    positionKey = _tagAddressReclaimerDqWzList[machineId];

                    if (machineId == "2")
                    {
                        positionValue = RedisString.Get(this.opcUrlD2 + positionKey);
                    }
                    else if (machineId == "3")
                    {
                        positionValue = RedisString.Get(this.opcUrlD3 + positionKey);
                    }
                    else if (machineId == "4")
                    {
                        positionValue = RedisString.Get(this.opcUrlD4 + positionKey);
                    }
                    else
                    {
                        positionValue = RedisString.Get(this.opcUrlD5 + positionKey);
                    }

                    string angleKey = "";
                    if (_tagAddressReclaimerDqJdList.ContainsKey(machineId))
                    {
                        angleKey = _tagAddressReclaimerDqJdList[machineId];
                        if (machineId == "2")
                        {
                            angleValue = RedisString.Get(this.opcUrlD2 + angleKey);
                        }
                        else if (machineId == "3")
                        {
                            angleValue = RedisString.Get(this.opcUrlD3 + angleKey);
                        }
                        else if (machineId == "4")
                        {
                            angleValue = RedisString.Get(this.opcUrlD4 + angleKey);
                        }
                        else
                        {
                            angleValue = RedisString.Get(this.opcUrlD5 + angleKey);
                        }

                        if (double.TryParse(positionValue, out double position) &&
                            double.TryParse(angleValue, out double angle))
                        {
                            return new ReclaimerStatus
                            {
                                MachineId = machineId,
                                CurrentPosition = position,
                                CurrentAngle = angle,
                                UpdateTime = DateTime.Now
                            };
                        }
                    }

                    WarnStatusThrottled($"无法获取大机{machineId}的位置或角度数据");
                }
                return null;
            }
            catch (Exception ex)
            {
                logger.Error($"获取大机{machineId}状态失败: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// 大机范围状态
        /// </summary>
        public class CameraRangeStatus
        {
            public string MachineId { get; set; }
            public double CurrentPosition { get; set; }
            public (double Start, double End) CurrentRange { get; set; }
            public DateTime LastUpdateTime { get; set; }
            public List<CameraInfo> CurrentCameras { get; set; }
            public CameraRangeStatus()
            {
                CurrentCameras = new List<CameraInfo>();
            }

            /// <summary>
            /// 判断位置是否仍在相同区间范围内
            /// </summary>
            public bool IsInSameRange(double newPosition)
            {
                // 允许的偏差范围（米）
                const double tolerance = 10.0;

                return Math.Abs(CurrentPosition - newPosition) <= tolerance;
            }

            /// <summary>
            /// 更新状态
            /// </summary>
            public void Update(double newPosition, List<CameraInfo> cameras)
            {
                CurrentPosition = newPosition;
                CurrentCameras = cameras ?? new List<CameraInfo>();
                LastUpdateTime = DateTime.Now;
            }
        }
    }
}
