using UnityEngine;
using Recruitment.SingletonStore;
using System;
using Unity.VisualScripting.Antlr3.Runtime.Misc;
using Unity.VisualScripting;

public struct TestData : ISingletonData
{
    public int Number;

    public TestData(int number)
    {
        Number = number;
    }
}
public struct Test123 : ISingletonData
{


    
}
public struct Test1234 : ISingletonData
{



}
public sealed class SingletonStoreSmokeTest : MonoBehaviour
{
    private void Start()
    {
        var store = new SingletonStore(2);

        Debug.Log(store.Has<TestData>()); // False

        store.AddOrUpdate(new TestData(10));
        Debug.Log(store.Has<TestData>()); // True

        store.Value<TestData>(out var first);
        Debug.Log(first.Number); // 10

        store.AddOrUpdate(new TestData(25));
        store.Value<TestData>(out var second);
        Debug.Log(second.Number); // 25

        Debug.Log(store.Remove<TestData>()); // True
        Debug.Log(store.Has<TestData>()); // False
    }

 
}