using System;
using System.Threading.Tasks;
using KFrame.Base;
using KFrame.UI;
using UnityEngine;

public class Entry : MonoBehaviour
{
    private void Start()
    {
        UIManager.Instance.OpenUI();

        KEventSystem.LogError += Debug.LogError;
        KEventSystem.Init();
        
        KEventSystem.Subscribe(nameof(WaitFiveSecond), WaitFiveSecond);
        KEventSystem.Subscribe<TaskTest>(TestEvent);
    }

    private void OnDestroy()
    {
        KEventSystem.Unsubscribe(nameof(WaitFiveSecond), WaitFiveSecond);
        KEventSystem.Unsubscribe<TaskTest>(TestEvent);
    }

    [ContextMenu(nameof(DispatchWithParam))]
    private async void DispatchWithParam()
    {
        Debug.Log("DispatchWithParam start");
        await KEventSystem.DispatchTask(new TaskTest(10));
        Debug.Log("DispatchWithParam end");
    }

    [ContextMenu(nameof(DispatchNoParam))]
    private async void DispatchNoParam()
    {
        Debug.Log("DispatchNoParam start");
        await KEventSystem.DispatchTask(nameof(WaitFiveSecond));
        Debug.Log("DispatchNoParam end");
    }

    private Task TestEvent(in TaskTest arg)
    {
        return TestEventInternal(arg);
    }
    
    private async Task TestEventInternal(TaskTest arg)
    {
        var tcs = new TaskCompletionSource<bool>();
        Debug.Log($"TestEventInternal start {arg.id}");
        DoSomeAsync(tcs);
        Debug.Log($"TestEventInternal end {arg.id}");
        await tcs.Task;
    }

    private async void DoSomeAsync(TaskCompletionSource<bool> tcs)
    {
        Debug.Log($"DoSomeAsync start");
        await Task.Delay(5000);
        Debug.Log($"DoSomeAsync end");
        tcs.SetResult(true);
    }

    private Task WaitFiveSecond()
    {
        return Task.Delay(5000);
    } 
}

public record TaskTest(int id);