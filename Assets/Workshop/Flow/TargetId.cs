namespace WorkshopVR
{
    /// <summary>
    /// 流程中可选择的步骤与常驻重置牌。显式写死数值，避免以后插入成员时
    /// Unity 已序列化的枚举值错位。
    /// </summary>
    public enum TargetId
    {
        None = 0, Hood = 1, Engine = 2, Harness = 3,
        Ignition1 = 4, Rail = 5, Injector1 = 6, Reset = 7
    }
}
