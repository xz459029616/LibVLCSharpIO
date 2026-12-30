namespace LibVLCSharpLg.entity
{
    public class BaseMaterial
    {
        /// <summary>
        /// 主键id
        /// </summary>
        public string id { get; set; }

        /// <summary>
        /// 物料编码
        /// </summary>
        public string code { get; set; }

        /// <summary>
        /// 物料名称
        /// </summary>
        public string name { get; set; }
        /// <summary>
        /// 密度
        /// </summary>
        public float density { get; set; }
        /// <summary>
        /// 
        /// </summary>
        public float size { get; set; }

        /// <summary>
        /// 
        /// </summary>
        public float moistureRate { get; set; }
        /// <summary>
        /// 休止角
        /// </summary>
        public float stackAngle { get; set; }
        /// <summary>
        /// 安全库存
        /// </summary>
        public float safeStock { get; set; }
        /// <summary>
        /// 颜色
        /// </summary>
        public string operationColor { get; set; }

        /// <summary>
        /// 颜色
        /// </summary>
        public string colorMaps { get; set; }

    }
}
