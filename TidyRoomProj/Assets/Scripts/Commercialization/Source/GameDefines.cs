// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
#region 常量

using System.Collections.Generic;
using UnityEngine;
using static System.Net.WebRequestMethods;

public abstract class GameDefines
{
    // Defaults live in one place; runtime fields receive independent array copies.
    private static readonly XrCode.CommercialConfig DefaultCommercialConfig = new XrCode.CommercialConfig();

    #region 打包相关
    public static string URL = ""; // Target-product URL is configured by CommercialSettings.
    public static bool ifIAA = false;                                                                       //默认 B 面（网赚金钱）。仅当后台 data 成功解析为 true 才切 A 面
    public static bool ifDebug = false;                                                                     //是否是debug模式
    public static bool ifSkipAD = false;                                                                    //是否跳过广告
    #endregion

    #region 游戏相关
    public static int Default_Prop1_Count = 5;                                                              //默认道具1（提示）数量
    public static int Default_Prop2_Count = 5;                                                              //默认道具2（网格）数量
    public static int Default_Prop3_Count = 5;                                                              //默认道具3（消除）数量

    public static int Max_Heart = 3;                                                                        //最大生命值

    public static int ROPE_MAX_LEVEL = 60;                                                                  //绳子拼图最大等级



    public static float Elimination_Money = 0.01f;
    public static float IAA_Elimination_Money = 1;

    public static float Elimination_Gem_Coefficient = 1f;                                                   //单次消除钻石;
    public static int Elimination_FlyMoneyCount = 8;                                                        //单次消除后飞行钱特效的数量

    #endregion

    #region 特效相关
    public static float GRE_StayTime = 1f;                                                                  //获取奖励特效持续时间（同时也是之后的飞物体特效的延迟时间）
    public static int GRE_FlyMoneyCount = 8;                                                                //奖励特效执行飞行钱特效时飞钱的数量
    public static float LTE_MoveTime = 0.5f;                                                                //关卡目标特效移入时间
    public static float LTE_StayTime = 2f;                                                                  //关卡目标特效持续时间
    public static float LTE_GoAwayTime = 0.5f;                                                              //关卡目标特效移出时间
    public static float CE_MoveTime = 0.2f;                                                                 //祝贺特效移入时间
    public static float CE_StayTime = 2f;                                                                   //祝贺特效持续时间
    public static Vector2 CE_Content_attemptTimes = new Vector2(1, 2);                                      //祝贺特效内容随机尝试次数
    //public static string nameString = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";   //随机名称数组
    public static string nameString = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";                                         //随机名称数组
    public static float FlyProp_MoveTime = 0.5f;                                                            //飞行道具持续时间
    public static float FlyMoney_MoveTime = 0.5f;                                                           //飞行钱持续时间
    public static float FlyMoney_DelayTime = 0.5f;                                                          //飞行钱延迟播放时间
    public static float FlyMoney_IntervalTime = 0.1f;                                                       //飞行钱间隔时间
    public static float FlyMoney_RandomSpawnDist = 100f;                                                    //飞行钱随机生成位置的区间
    public static float FlyMoneyTip_DelayTime = 1f;                                                         //飞行钱提示延迟播放时间
    public static float FlyMoneyTip_MoveTime = 2f;                                                          //飞行钱提示持续时间
    public static float FlyMoneyTip_MoveDist = 60f;                                                         //飞行钱提示移动距离
    public static float DifficultyUp_StayTime = 1;                                                          //难度提升特效持续时间
    public static Vector2 TargetArriveTime = new Vector2(1, 2);                                             //关卡目标特效随机时间
    #endregion

    #region 兑现相关
    public static float[] Withdrawal_Quota = new float[6]                                                   //可兑现金额固定区间
    {3000, 4000, 5000, 6000, 7000, 8000};
    public static Vector2 Withdrawal_RQuota = new Vector2(2000, 4000);                                      //可兑现金额随机区间1
    public static int[] WithdrawalLevels = new int[3] { 1, 2, 6 };                                          //可兑现关卡
    public static float MinWithdrawalAmount = 4000;                                                         //最低兑现金额
    public static Vector2 WithdrawalAmountRandomTime = new Vector2(1f, 3f);                                 //兑现进度界面随机延迟显示时间
    public static int checkInDay = 7;                                                                       //签到天数
    public static int checkInLevel = 5;                                                                     //每日通关次数
    #endregion

    #region UI打开、关闭动画时间
    public static float ShowAnimTime = 0.25f;                                                               //UI动画打开持续时间
    public static float HideAnimTime = 0.25f;                                                               //UI动画关闭持续时间
    #endregion

    #region 默认语言&支付方式及其相关
    public static string Default_Channels = "0";                                                            //默认支付方式
    public static string Default_Mark = "$";                                                                //默认货币符号
    public static int Default_Decimal = 2;                                                                  //默认小数点位
    public static int Default_ExchangeRate = 1;                                                             //默认汇率
    public static ELanguageType Default_Language = ELanguageType.English;                                   //默认语言
    public static int Default_NANP = 1;                                                                     //默认国际长途电话区号
    public static string Default_Language2 = "English";                                                     //默认语言（标题用）
    public static bool UsRewardType = false;                                                                //是否根据国家切换币种



    public static string Default_SingleGem = "Prefab/UI/Money/gem";                                            //默认钻石路径
    public static string Default_SingDuileGem = "Prefab/UI/Money/zuanshi_image";                                            //默认钻石堆路径


    #endregion

    #region 各种路径

    #region 奖励特效小图标路径

    public static string ERIAAMoneyIconPath = "Prefab/UI/LuckySpinIcons/icon_qianbi_IAA";                      //一叠硬币
    public static string ERAddSpaceIconPath = "Prefab/UI/FuncIcon/Bottle";                         //添加瓶子
    public static string ERAddPromptIconPath = "UINew/dengpao";                         
    public static string ERAddGuidIconPath = "UINew/chizi";                 
    public static string ERClearIconPath = "Prefab/UI/FuncIcon/icon_mofab";                               //清除道具
    public static string ERHammerIconPath = "Prefab/UI/FuncIcon/icon_shuaxin";                             //回退道具
    #endregion

    #region 幸运转盘小图标路径
    public static string LSMoneyIconPath = "Prefab/UI/LuckySpinIcons/icon_qianbi.png";                             //一叠钱
    public static string LSIAAMoneyIconPath = "Prefab/UI/LuckySpinIcons/icon_qianbi_IAA";                      //一叠硬币
    public static string LSUnlockIconPath = "Prefab/UI/FuncIcon/SFuncIcon_Coil.png";                               //解锁线轴道具
    #endregion

    #endregion

    public static float TimerReward_Interval = 30;  // 定时奖励间隔（秒）（开关关闭时使用）
    public static Dictionary<int, float> LevelTimerConfig = new Dictionary<int, float>();
    public static Dictionary<int, int> LevelMapConfig = new Dictionary<int, int>();

    #region 所有玩家总收入相关
    public static float SCB_moveTime = 0.5f;                                                                //移动时间
    public static float SCB_intervalTime = 1f;                                                              //间隔时间
    public static float SCBTipDisc = 260;                                                                   //移动距离
    public static int WTPlayers = 52034;                                                                    //总兑现人数
    public static float WTMoney = 4978.64f;                                                                 //总兑现金额
    public static int WTSurpass = 97;                                                                       //总超过游戏
    #endregion

    #region 幸运转盘相关
    public static int LS_CheckCount = 30;                                                                   //每完成X次线轴，弹一次弹窗
    public static List<float> LS_Angles = new List<float>() { 33, 95, 153, 210, 266, 327 };                   //转盘对应角度
    public static int LS_rotateCount = 6;                                                                   //旋转圈数
    public static float LS_rotateTime = 2f;                                                                 //转完所需时间
    public static float lowSpinReward = 0.015f;                                                             //15关后的转盘奖励系数
    #endregion

    #region 玩家等级相关
    public static int EXP_Single = 2;                                                                       //单次消除获取的经验
    #endregion

    #region 幸运奖励界面相关

    public static int[] ClockLvArr = (int[])DefaultCommercialConfig.ClockLvArr.Clone();
    public static int[] ClockTimeArr = (int[])DefaultCommercialConfig.ClockTimeArr.Clone();
    public static int LimitLinkCount = DefaultCommercialConfig.LimitLinkCount;
    public static float LuckyReward_MinRemainSeconds = 10f;
    public static int LuckMomentStartLogical = 3;
    public static int FirstLuckMomentCount = 7;
    public static int LuckMoment_Count_Max = 55;

    public static float Initial_Min = 18f;                                                                  //初始Min
    public static float DecayCoeff_Min = 16f;                                                               //最小衰减系数
    public static float LogSpeed_Min = 0.6f;                                                                //对数增速系数
    public static float Floor_Min = 0.1f;                                                                   //Min下限

    public static int LR_MaxRefuseCount = 3;                                                                //每拒绝X次强制一次广告
    public static int PopupAdWeight = 50;                                                                   //决定播的是插屏还是激励
    public static int PopupAdWeight1 = 50;                                                                  //决定播的是插屏还是激励2（再popupLevel关后）

    public static int PopupLevel = 15;                                                                      //在X关后改变部分相关规则

    #endregion








    public static int SmallLevelGroupStart = 9;
    public static int SmallLevelGroupEnd = 17;

    public static int LevelMax = 165;  // 关卡最大值

    public static int FirstGuideId = 10001;//第一引导步骤

    #region 其他

    public static string NameString = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";               //随机名称数组

    public static string ArrowObjPath = "Prefabs/Game/Arrow.prefab";                                        //箭头预制体路径
    public static string GridCellObjPath = "Prefabs/Game/GridCell.prefab";                                  //网格预制体路径

    public static string ERHintIconPath = "Sprites/UI/FuncIcon/SFuncIcon_Prop1.png";                        //提示道具图标路径
    public static string ERGridIconPath = "Sprites/UI/FuncIcon/SFuncIcon_Prop2.png";                        //网格道具图标路径
    public static string ERRemoveIconPath = "Sprites/UI/FuncIcon/SFuncIcon_Prop3.png";                      //消除道具图片路径

    public static string LevelPath = "Json/Levels/Level_{0}.json";                                          //关卡路径

    public static List<Color> ArrowColors = new()                                                           //线条颜色可选集合
    {
        new Color32(94,230,255,255),
        new Color32(108,255,181,255),
        new Color32(111,168,255,255),
        new Color32(180,140,255,255),
        new Color32(255,158,122,255),
        new Color32(255,217,102,255),
        new Color32(255,127,168,255),
        new Color32(77,255,210,255),
        new Color32(201,182,255,255),
        new Color32(182,255,106,255)
    };

    public static int GridLineSortingOrder = 0;                                                             //网格预制体图片层级？

    public static Vector2 CellSize = new Vector2(1, 1);
    public static bool IncludeDiagonals = false;

    public static string SMoneyIcon = "Sprites/UI/Money/Small/icon_qianbi.png";                             //钱币小图片
    public static string SIAAMoneyIcon = "Sprites/UI/Money/Small/icon_qianbi_IAA.png";                      //IAA钱币小图片
    public static string MMoneyIcon = "Sprites/UI/Money/Middle/icon_qianbidui.png";                         //钱币中图片
    public static string MIAAMoneyIcon = "Sprites/UI/Money/Middle/IAAStars.png";                            //IAA钱币中图片
    public static string BMoneyIcon = "Sprites/UI/Money/Big/coin_big_us.png";                               //钱币大图片
    public static string BIAAMoneyIcon = "Sprites/UI/Money/Big/img_coinsIAA.png";                           //IAA钱币大图片

    public static Vector2 HighValue = new Vector2(200, 1000);                                               //高价值提现区间

    public static bool LevelDiffMode = DefaultCommercialConfig.LevelDiffMode;

    public static Vector2 ScollingTipAnimMoney = new Vector2(100, 1000);                                    //滑动提示金额
    public static float ScollingTipAnimTime = 10;                                                           //滑动提示持续时间
    public static float ScollingTipAnimInterval = 20;                                                       //滑动提示显示间隔时间

    public static int LuckyUserNumber = 6;                                                                  //第X位幸运用户
    public static float DiffVal = DefaultCommercialConfig.DiffVal;                                                                   //补钱差额常量
    public static float durationTargetMinutes = 20f;                                                        //时长阶段目标（游戏分钟）
    public static float durationTimeScale = 0.5f;                                                           //现实 2 秒记 1 秒游戏时间
    public static float durationIdlePauseSeconds = 15f;                                                     //无操作暂停

    public static int ActAdWeight = 50;                                                                     //旧单值权重，主动广告已改按逻辑关取后台权重
    public static int PasAdWeight = 50;

    public static bool OpenScreenAd = DefaultCommercialConfig.OpenScreenAd;
    public static float OpenScreenTime = 2f;

    public static int[] PassiveAdLvArr = (int[])DefaultCommercialConfig.PassiveAdLvArr.Clone();
    public static int[] PassiveAdWeightArr = (int[])DefaultCommercialConfig.PassiveAdWeightArr.Clone();
    public static int[] ActiveAdLvArr = (int[])DefaultCommercialConfig.ActiveAdLvArr.Clone();
    public static int[] ActiveAdWeightArr = (int[])DefaultCommercialConfig.ActiveAdWeightArr.Clone();
    public static int[] PassiveCountArr = (int[])DefaultCommercialConfig.PassiveCountArr.Clone();
    public static int[] PassiveCountLvArr = (int[])DefaultCommercialConfig.PassiveCountLvArr.Clone();
    public static string[] PsvCountWeight = (string[])DefaultCommercialConfig.PsvCountWeight.Clone();
    public static bool ActAdResetPsv = DefaultCommercialConfig.ActAdResetPsv;
    public static int AfInitLevel = DefaultCommercialConfig.AfInitLevel;
    public static string Version_A = DefaultCommercialConfig.Version;
    public static Vector2Int WeightAdRange = new Vector2Int(1, 100);

    public static float AFWaitTime = 10;                                                                    //等待AF的相应时间
    public static bool AFJustState = true;                                                                  //是否激活“根据AF的数据来判断否为自然量用户”的竞争

    #endregion



}
#endregion

#region 枚举

/// <summary>
/// 游戏状态
/// </summary>
public enum EGameState
{
    Load,             //加载游戏
    Start,            //开始游戏
    Run,              //运行游戏
    Pause,            //暂停游戏
    Exit,             //退出游戏
}

/// <summary>
/// UI类型枚举  和ui表配置一一对应
/// </summary>
public enum EUIType
{
    ENone = 0,
    EUIGamePlay = 1,
    EUILoading = 2,
    EUINotice = 3,
    EUISetting = 4,
    EUIReStart = 5,
    EUIProp = 6,
    EUIWithdrawGoal = 7,
    EUIWithdrawHistory = 8,
    EUIWithdrawInformation = 9,
    EUIWithdrawPayment = 10,
    EUIWithdrawConfirm = 11,
    EUIWithdrawProgress = 12,
    EUIWithdrawKeepEarn = 13,
    EUIWithdrawContinue = 14,
    EUIWithdrawTarget = 15,
    EUIEffect = 16,
    EUIRewardMsg = 17,
    EUIUserLevel = 18,
    EUILevelFail = 19,
    EUILevelSuccess = 20,
    EUILuckyReward = 21,
    EUILuckySpin = 22,
    EUIGuide = 23,
    EUILuckyUser = 24,
    EUIWithdrawableMultiple = 44,
    EUIWithdrawStatus = 45,
    EUIEarningTipsPanel = 46,
    EUIEnterInfo = 47,



    GamePlayerView1,
    Tutorial,
    SettingsView,
    ProfileView,
    FinishView,
    WarningView,
    UserLevelView,
    ReStartView,
    ChallangeSuccessView,
    UIEffectView,
    LuckySpinView,
    PropView,
    RewardView,
    NewGamePlay,
    LoadingView,
    NoticeView,
    GamePlayerView,
    WithdrawView,
    FailView,
}

/// <summary>
/// 场景类型枚举
/// </summary>
public enum ESceneType : byte
{
    Game = 1,          //主城场景
    Meun = 2,               //主菜单      
}

/// <summary>
/// UI状态
/// </summary>
public enum EUIState
{
    EUIHiding,
    EUIOpened,
    EUIClosed,
}

/// <summary>
/// 监听接口
/// </summary>
public enum EMsgCode : int
{
    EC2S_Login = 1001, //登录
    ES2C_Login = 1002,
}

/// <summary>
/// 多语言
/// </summary>
public enum ELanguageType : int
{
    None = 0,
    Chinese_s = 1,
    Chinese_t = 2,
    English = 3,
    German = 4,
    Japanese = 5,
    Brazilian_Portuguese = 6,
    French = 7,
    Spanish = 8,
    Korean = 9,
    Indonesian = 10,
    Russian = 11,
    Hindi = 12,
    Thai = 13,
    Turkish = 14,
    Arabic = 15,

    LengthTest = 99,
}




public enum AdDisplayFailed
{
    InitFailed,
    AdLoadFailed
}
/// <summary>
/// 广告来源
/// </summary>
public enum EAdSource
{
    LevelSuccessReward,//关卡成功广告
    RewardSuccessReward,//奖励广告
    LuckyRewardRefuse,//幸运一刻拒绝X次后强制弹广告
    LevelSuccessRefuse,//关卡成功拒绝X次后强制弹广告
    LevelFail,//关卡失败继关
    HintProp,//提示道具
    GridProp,//网格道具
    LuckyReward,//幸运一刻

    Prop,//道具界面
    Unlock,//解锁
    AddbottleProp,//添加瓶子
    ClearpProp,//清除
    UndoProp,//解锁
    AppOpen,
}


/// <summary>
/// 奖励类型
/// </summary>
public enum ERewardType
{
    Money = 0,
    Hint = 1,
    Grid = 2,
    Remove = 3,

    AddBottle,
    Clear,
    Undo,
    Prompt,
    Guid,
    Gem,

}
//广告类型
public enum EAdtype
{
    Reward,//激励
    Interstitial,//插屏
    Banner,//横幅
}
/// <summary>
/// 转盘奖励类型（参考表LuckySpin.xlsx）
/// </summary>
public enum ELuckySpinRewardType : int
{
    Money = 0,
    Hint = 1,
    Grid = 2,
    Remove = 3,

    AddBottle,
    Clear,
    Undo,
    Prompt,
    Guid,
    Gem,
}


/// <summary>
/// 奖励类型特效用结构体
/// </summary>
public struct ERewardItemStruct
{
    public ERewardType Type;
    public float Count;
}

/// <summary>
/// 支付类型（与表格PayChannel的sn一一对应）
/// </summary>
public enum EPayType : int
{
    None = -1,
    PayPal = 0,
    Venmo = 1,
    Zelle = 2,
    E_Transfer = 3,
    Mercado = 4,
    BBVA = 5,
    Pix = 6,
    PicPay = 7,
    Skrill = 8,
    Revolut = 9,
    Sofort = 10,
    Paylib = 11,
    PayPay = 12,
    CashApp = 13,
    Other = 14,
}

/// <summary>
/// 支付所填写的信息的类型（与表格PayChannel的infoType一一对应）
/// </summary>
public enum EPOEType : int
{
    Email = 1,//邮箱
    Phone = 2,//电话
    POE = 3,//电话or邮箱
}

public enum UIWTOpenType : int
{
    FirstTarget = 0,
    AVPTarget,
    VPTarget,
    SVPTarget,
    SVPMoneyTarget,
    FinishTarget1,
    FinishTarget2,
    EarningGoal,
}

public enum CompetitionKey
{
    IfIAA,
    IFAF,
}

#endregion

}
