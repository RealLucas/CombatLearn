using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CoroutineQueue : MonoBehaviour
{
    private Func<IEnumerator, Coroutine> m_CoroutineStarter;
    private Queue<object> m_Queue = new Queue<object>();  // 任务队列，存储 IEnumerator 或 Action
    private int m_MaxConcurrent;                           // 最大并发数
    private int m_RunningCount = 0;                        // 当前正在运行的任务数

    public CoroutineQueue(int maxConcurrent, Func<IEnumerator, Coroutine> coroutineStarter)
    {
        if (maxConcurrent < 1) throw new ArgumentException("maxConcurrent must be >= 1");
        m_MaxConcurrent = maxConcurrent;
        m_CoroutineStarter = coroutineStarter;
    }

    public void Run(IEnumerator coroutine)
    {
        if (m_RunningCount < m_MaxConcurrent)
        {
            m_RunningCount++;
            m_CoroutineStarter(CoroutineRunner(coroutine));
        }
        else
        {
            m_Queue.Enqueue(coroutine);
        }
    }

    public void RunCallback(Action callback)
    {
        if (m_RunningCount < m_MaxConcurrent)
        {
            m_RunningCount++;
            // 直接执行回调，无需包装为 IEnumerator
            callback();
            m_RunningCount--;
            StartNext();
        }
        else
        {
            m_Queue.Enqueue(callback);
        }
    }

    public void Clear()
    {
        m_CoroutineStarter = null;
        m_Queue.Clear();
        m_MaxConcurrent = 1;
        m_RunningCount = 0;
    }

    private IEnumerator CoroutineRunner(IEnumerator coroutine)
    {
        // 手动遍历 IEnumerator，避免产生额外的迭代器对象
        while (coroutine.MoveNext())
        {
            yield return coroutine.Current;
        }
        m_RunningCount--;
        StartNext();
    }

    private void StartNext()
    {
        // 填充可用的并发槽
        while (m_RunningCount < m_MaxConcurrent && m_Queue.Count > 0)
        {
            var item = m_Queue.Dequeue();
            if (item is IEnumerator nextCoroutine)
            {
                m_RunningCount++;
                m_CoroutineStarter(CoroutineRunner(nextCoroutine));
            }
            else if (item is Action nextCallback)
            {
                m_RunningCount++;
                nextCallback();
                m_RunningCount--;
            }
        }
    }
}
