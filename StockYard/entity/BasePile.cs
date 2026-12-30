using System.Collections.Generic;

namespace LibVLCSharpLg.entity
{


    public class BasePileUpdateTag
    {
        /// <summary>
        /// 主键id
        /// </summary>
        public string id { get; set; }


        /// <summary>
        /// 料堆编码
        /// </summary>
        public string code { get; set; }

        /// <summary>
        /// 料堆名称
        /// </summary>
        public string name { get; set; }


        /// <summary>
        /// 料堆x开始位置
        /// </summary>
        public float xstartStation { get; set; }

        /// <summary>
        /// 料堆x结束位置
        /// </summary>
        public float xendStation { get; set; }

        /// <summary>
        /// 料堆y开始位置
        /// </summary>
        public float ystartStation { get; set; }

        /// <summary>
        /// 料堆y结束位置
        /// </summary>
        public float yendStation { get; set; }


        public string workXstartStation { get; set; }
        public string workXendStation { get; set; }
        public string workYstartStation { get; set; }
        public string workYendStation { get; set; }
        public float xcutStation { get; set; }

        /// <summary>
        /// 备注
        /// </summary>
        public string remarks { get; set; }

    }
    public class BasePile
    {
        /// <summary>
        /// 主键id
        /// </summary>
        public string id { get; set; }

        /// <summary>
        /// 料场编码
        /// </summary>
        public int warehouseId { get; set; }

        /// <summary>
        /// 料条编码
        /// </summary>
        public string barCode { get; set; }

        /// <summary>
        /// 料堆编码
        /// </summary>
        public string code { get; set; }

        /// <summary>
        /// 料堆名称
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// 物料批号
        /// </summary>
        public string batchcode { get; set; }

        /// <summary>
        /// 开始位置
        /// </summary>
        public float startStation { get; set; }

        /// <summary>
        /// 结束位置
        /// </summary>
        public float endStation { get; set; }

        /// <summary>
        /// 料堆对应位置(1:号堆，2：2号堆  3 3号堆 4 4号堆 5 5号堆 6 6号堆)  新增
        /// </summary>
        public int station { get; set; }

        /// <summary>
        /// 组
        /// </summary>
        public int group { get; set; }
        /// <summary>
        /// 体积
        /// </summary>
        public float volume { get; set; }
        /// <summary>
        /// 上限重量
        /// </summary>
        public float upQuantity { get; set; }
        /// <summary>
        /// 上限报警重量
        /// </summary>
        public float upAlarmQty { get; set; }
        /// <summary>
        /// 高度
        /// </summary>
        public float height { get; set; }
        /// <summary>
        /// 物料集合
        /// </summary>
        public BaseMaterial operationMaterialVO { get; set; }
        /// <summary>
        /// 库存
        /// </summary>
        public float realityQuantity { get; set; }

        /// <summary>
        /// 堆料是否可操作状态 0 禁止
        /// </summary>
        public string stackingStatus { get; set; }
        /// <summary>
        /// 取料是否可操作状态
        /// </summary>
        public string pickingStatus { get; set; }

        /// <summary>
        /// 堆料是否可选择堆料状态 0 未选择 1 选择堆料
        /// </summary>
        public string stackingLocking { get; set; }
        /// <summary> 
        /// 取料是否可选择取料状态 0 未选择 1 选择取料
        /// </summary>
        public string pickingLocking { get; set; }
        /// <summary>
        /// 备注
        /// </summary>
        public string remarks { get; set; }

        /// <summary>
        /// 物料编码
        /// </summary>
        public string materialCode { get; set; }
    }


    public class SumBasePile
    {
        /// <summary>
        ///序号
        /// </summary>
        public int No { get; set; }


        /// <summary>
        /// 料堆名称
        /// </summary>
        public string name { get; set; }

        /// <summary>
        /// 总体积
        /// </summary>
        public float volume { get; set; }
        /// <summary>
        /// 总重量
        /// </summary>
        public float upQuantity { get; set; }


    }
}
