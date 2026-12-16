// Arrow baseline, isolated behind production host adapters. See migration documentation.
namespace TidyCommercial {
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class PlayerPrefDefines
{
    private static string GetKey(string baseKey)
    {
        if (GameDefines.ifIAA)
        {
            return $"IAA_{baseKey}";
        }
        return baseKey;
    }

    // 系统相关
    public static string ifIAA = GetKey("WaterPouringPuzzle_ifIAA");                                        // 是否为IAA模式
    public static string start = GetKey("Start");                                                           // 是否首次启动

    public static string SuserID => GetKey("SuserID");                                                      // UserModule_玩家ID
    // 玩家信息相关
    public static string userLevel => GetKey("WaterPouringPuzzle_userLevel");                               // UserModule_玩家等级
    public static string userExp => GetKey("WaterPouringPuzzle_userExp");                                   // UserModule_玩家当前经验
    public static string userName => GetKey("WaterPouringPuzzle_userName");                                 // UserModule_玩家姓名
    public static string userID => GetKey("WaterPouringPuzzle_userID");                                     // UserModule_玩家ID

    //游戏道具相关
    public static string prop1Num => GetKey("Prop1Num");                                                    // PlayerModule_道具1数量
    public static string prop2Num => GetKey("Prop2Num");                                                    // PlayerModule_道具2数量
    public static string prop3Num => GetKey("Prop3Num");                                                    // PlayerModule_道具3数量

    // 游戏进度相关
    public static string level => GetKey("CurrentLevel");                                                   // 当前关卡
    public static string heart => GetKey("Heart");                                                          // 当前生命


    //消除次数相关
    public static string currentEliminationCount => GetKey("CurrentEliminationCount");                      // 当前轮次消除次数（达到40重置）
    public static string totalEliminationCount => GetKey("TotalEliminationCount");                          // 总消除次数（永久累积）

    // 货币相关
    public static string money => GetKey("Coin");                                                           // 金币数量
    public static string diamond => GetKey("Gems");                                                         // 钻石数量

    // 道具相关
    public static string undo => GetKey("Undo");                                                            // 撤销次数
    public static string AddBottleCount => GetKey("ADDBottleCount");                                        // add瓶子次数
    public static string AddName => GetKey("ADDName");                                                      // 名字
    public static string AddDay => GetKey("AddDay");                                                        // 天数
    public static string AddPhone => GetKey("ADDPhone");                                                    // 电话
    public static string AddEmail => GetKey("ADDEmail");                                                    // 邮箱
    public static string AddIndex => GetKey("ADDIndex");                                                    // 邮箱
    public static string History => GetKey("History");                                                      // 历史记录
    public static string Stage => GetKey("Stage");                                                          // 当前阶段
    public static string ClearColorCount => GetKey("ClearColorCount");                                      // 清除次数

    // 阶段5登录追踪相关
    public static string Stage5_StartDay => GetKey("Stage5_StartDay");                                      // 进入阶段5时的起始登录天数
    public static string Stage5_CurrentCycle => GetKey("Stage5_CurrentCycle");                              // 阶段5当前周期进度

    // 设置相关
    public static string musicToggle => GetKey("Music");                                                    //音乐设置
    public static string soundToggle => GetKey("Sound");                                                    //音效设置
    public static string vibrateToggle => GetKey("Vibrate");                                                //震动设置

    // 教程相关
    public static string LevelTutorialShown => GetKey("LevelTutorialShown");                                // 关卡教程是否已显示（格式：LevelTutorialShown_关卡索引）
    public static string ifTutorial => GetKey("IfTutorial");
    public static string curStep => GetKey("CurStep");

    public static string MaxUnlockedStage => GetKey("MaxUnlockedStage");                                    // 已经解锁的最大阶段

    public static string LastLoginDateKey => GetKey("LastLoginDate");
    public static string LastLoginTimestampKey => GetKey("LastLoginTimestamp");
    public static string LoginDayCountKey => GetKey("LoginDayCount");
    public static string LoginDayHistoryKey => GetKey("LoginDayHistory");

    public static string HasShownRewardAtLevel3 => GetKey("HasShownRewardAtLevel3");
    public static string HasShownRewardAtLevel9 => GetKey("HasShownRewardAtLevel19");


    public static string HasShownStage4 => GetKey("HasShownStage4");                                        // 是否已显示阶段4的提示

    public static string wStatu => GetKey("wStatu");                                                        //当前兑现方式
    public static string wTarget => GetKey("wTarget");                                                      //兑现方式为目标金额时的目标数值
    public static string wStatuV4 => GetKey("wStatuV4Stage");
    public static string wProgress => GetKey("wProgress");
    public static string durationAccumulated => GetKey("durationAccumulated");
    public static string hasClaimedMoneyBonus => GetKey("hasClaimedMoneyBonus");
    public static string statusDisplayStatu => GetKey("statusDisplayStatu");
    public static string wCurCheckIn => GetKey("wCurCheckIn");
    public static string wCurCheckInLevel => GetKey("wCurCheckInLevel");
    public static string checkInDate => GetKey("checkInDate");
    public static string lastSettledLogical => GetKey("lastSettledLogical");
    public static string applicationTime => GetKey("applicationTime");
    public static string orderNumber => GetKey("orderNumber");
    public static string stageGuideProgress => GetKey("stageGuideProgress");
    public static string stageGuideDuration => GetKey("stageGuideDuration");
    public static string stageGuideTargetW => GetKey("stageGuideTargetW");
    public static string stageGuideCheckIn => GetKey("stageGuideCheckIn");
    public static string hasShownFirstLuckMoment => GetKey("hasShownFirstLuckMoment");
    public static string hasClaimedFirstChest50 => GetKey("hasClaimedFirstChest50");

    public static string whRecords => GetKey("WHRecords");                                                  //兑现记录
    public static string canWithdraw => GetKey("CanWithdraw");                                              //是否能够点击兑现

    public static string ePayType => GetKey("EPayType");                                                    //兑现方式

    public static string wName => GetKey("WName");
    public static string wPhoneOrEmail => GetKey("WPhoneOrEmail");

    public static string totalAdCount => GetKey("LinkGame_totalAdCount");               //总观看广告数
    public static string totalAdRevenue => GetKey("LinkGame_totalAdRevenue");           //总广告收入
}
}
