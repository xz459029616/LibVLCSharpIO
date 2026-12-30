namespace LibVLCSharpLg.entity
{
    public class OpcTag
    {
        /// <summary>
        /// 
        /// </summary>
        public string id { get; set; }
        /// <summary>
        /// opc节点中文名
        /// </summary>
        public string tagName { get; set; }
        /// <summary>
        /// opc节点
        /// </summary>
        public string tagAddress { get; set; }
        public string tagDescription { get; set; }
        /// <summary>
        /// opc节点类型（0：数字量，1：模拟量）
        /// </summary>
        public string tagType { get; set; }
        public string tagValue { get; set; }
        /// <summary>
        /// 点位写入类型,0:写入DB,1:写入PLC,2:写入DB与PLC
        /// </summary>
        public string tagWriteType { get; set; }
        /// <summary>
        /// 点位信号类型,0:长信号,1:脉冲信号
        /// </summary>
        public string tagSignalType;
        /// <summary>
        /// 点位处理类型,0:单个点位控制展示,1:料线组合控制点位,2:组合点位判断展示,3:组合点位逻辑控制
        /// </summary>
        public string tagProcessingType;
        /// <summary>
        /// 点位逻辑处理公式
        /// </summary>
        public string tagLogicProcessingFormula;
        public string displayCode { get; set; }
        public string tagBackAddress { get; set; }
    }
}
