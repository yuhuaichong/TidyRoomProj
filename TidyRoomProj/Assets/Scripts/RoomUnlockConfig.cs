using System;
using System.Collections.Generic;
using System.Globalization;
using Google.Protobuf;
using Google.Protobuf.WellKnownTypes;
using UnityEngine;
using Enum=System.Enum;

namespace TidyRoom
{
    public enum RoomUnlockCost {Ad,Coin}
    [Serializable] public sealed class RoomUnlockStep
    {
        public RoomUnlockCost Type;
        public int Price;
    }
    [Serializable] public sealed class RoomUnlockConfig
    {
        public const string DefaultSlot="{\"InitialCount\":5,\"Unlocks\":[{\"Type\":\"Ad\"},{\"Type\":\"Ad\"}]}";
        public const string DefaultBucket="{\"InitialCount\":2,\"Unlocks\":[{\"Type\":\"Ad\"}]}";
        public int InitialCount;
        public List<RoomUnlockStep> Unlocks=new List<RoomUnlockStep>();
        public int Initial(int physical)=>Mathf.Clamp(InitialCount,1,physical);
        public int Maximum(int physical)=>Initial(physical)+Math.Min(Unlocks.Count,physical-Initial(physical));
        public RoomUnlockStep StepAt(int index,int physical)
        {
            int step=index-Initial(physical);
            return step>=0 && index<Maximum(physical)?Unlocks[step]:null;
        }
        public void Validate()
        {
            Unlocks??=new List<RoomUnlockStep>();Unlocks.RemoveAll(step=>step==null);
            foreach(var step in Unlocks)
                if(!Enum.IsDefined(typeof(RoomUnlockCost),step.Type) || step.Type==RoomUnlockCost.Coin && step.Price<1)step.Type=RoomUnlockCost.Ad;
        }
        public RoomUnlockConfig Clone()=>JsonUtility.FromJson<RoomUnlockConfig>(JsonUtility.ToJson(this));
        static Value Field(Struct value,string name)
        {
            foreach(var pair in value.Fields)if(string.Equals(pair.Key,name,StringComparison.OrdinalIgnoreCase))return pair.Value;
            return null;
        }
        static int Number(Value value,int fallback=0)
        {
            if(value==null || value.KindCase==Value.KindOneofCase.NullValue)return fallback;
            return value.KindCase==Value.KindOneofCase.NumberValue?Convert.ToInt32(value.NumberValue):int.Parse(value.StringValue,CultureInfo.InvariantCulture);
        }
        static RoomUnlockConfig Decode(string json)
        {
            var raw=JsonParser.Default.Parse<Struct>(json);if(raw==null)return null;
            var result=new RoomUnlockConfig{InitialCount=Number(Field(raw,"InitialCount"))};var steps=Field(raw,"Unlocks");
            if(steps?.KindCase==Value.KindOneofCase.ListValue)
                foreach(var value in steps.ListValue.Values)
                {
                    if(value.KindCase==Value.KindOneofCase.NullValue)continue;
                    if(value.KindCase!=Value.KindOneofCase.StructValue)throw new FormatException("Unlock steps must be objects.");
                    var type=Field(value.StructValue,"Type");var cost=RoomUnlockCost.Ad;
                    if(type!=null && type.KindCase!=Value.KindOneofCase.NullValue)
                    {
                        if(type.KindCase==Value.KindOneofCase.NumberValue)cost=(RoomUnlockCost)Number(type);
                        else if(!Enum.TryParse(type.StringValue,true,out cost))throw new FormatException("Unknown unlock type.");
                    }
                    result.Unlocks.Add(new RoomUnlockStep{Type=cost,Price=Number(Field(value.StructValue,"Price"))});
                }
            result.Validate();return result;
        }
        public static RoomUnlockConfig Parse(string json,string fallback)
        {
            if(!string.IsNullOrEmpty(json) && json!="{}" && json.Trim()!="null")
                try{return Decode(json)??Decode(fallback);}catch(Exception error) when(error is System.IO.IOException || error is FormatException || error is OverflowException || error is InvalidOperationException || error is ArgumentException){}
            // External malformed JSON uses the original fallback, without reproducing Console errors.
            return Decode(fallback);
        }
    }
}
