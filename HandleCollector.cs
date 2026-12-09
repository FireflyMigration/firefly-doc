using System;
using System.Threading;

namespace Firefly.Box.UI.GDI
{
    delegate void HandleChangeEventHandler(string handleType, IntPtr handleValue, int currentHandleCount);

    sealed class HandleCollector
    {
        static int handleTypeCount;
        static HandleType[] handleTypes;
        static object internalSyncObject = new object();
        static int suspendCount;

        internal static IntPtr Add(IntPtr handle, int type)
        {
            handleTypes[type - 1].Add(handle);
            return handle;
        }

        internal static int RegisterType(string typeName, int expense, int initialThreshold)
        {
            lock (internalSyncObject)
            {
                if ((handleTypeCount == 0) || (handleTypeCount == handleTypes.Length))
                {
                    HandleType[] destinationArray = new HandleType[handleTypeCount + 10];
                    if (handleTypes != null)
                    {
                        Array.Copy(handleTypes, 0, destinationArray, 0, handleTypeCount);
                    }
                    handleTypes = destinationArray;
                }
                handleTypes[handleTypeCount++] = new HandleType(expense, initialThreshold);
                return handleTypeCount;
            }
        }

        internal static IntPtr Remove(IntPtr handle, int type)
        {
            return handleTypes[type - 1].Remove(handle);
        }

        internal static void ResumeCollect()
        {
            var collect = false;
            lock (internalSyncObject)
            {
                if (suspendCount > 0)
                {
                    suspendCount--;
                }
                if (suspendCount == 0)
                {
                    for (int i = 0; i < handleTypeCount; i++)
                    {
                        lock (handleTypes[i])
                        {
                            if (handleTypes[i].NeedCollection())
                            {
                                collect = true;
                            }
                        }
                    }
                }
            }
            if (collect)
            {
                GC.Collect();
            }
        }

        internal static void SuspendCollect()
        {
            lock (internalSyncObject)
            {
                suspendCount++;
            }
        }

        class HandleType
        {
            readonly int deltaPercent;
            int handleCount;
            int initialThreshHold;
            int threshHold;

            internal HandleType(int expense, int initialThreshHold)
            {
                this.initialThreshHold = initialThreshHold;
                this.threshHold = initialThreshHold;
                this.deltaPercent = 100 - expense;
            }

            internal void Add(IntPtr handle)
            {
                if (handle == IntPtr.Zero) return;
                
                var collect = false;
                lock (this)
                {
                    this.handleCount++;
                    collect = this.NeedCollection();
                }
                if (collect)
                {
                    GC.Collect();
                    int millisecondsTimeout = (100 - this.deltaPercent) / 4;
                    Thread.Sleep(millisecondsTimeout);
                }
            }

            internal bool NeedCollection()
            {
                if (HandleCollector.suspendCount <= 0)
                {
                    if (this.handleCount > this.threshHold)
                    {
                        this.threshHold = this.handleCount + ((this.handleCount * this.deltaPercent) / 100);
                        return true;
                    }
                    int num = (100 * this.threshHold) / (100 + this.deltaPercent);
                    if ((num >= this.initialThreshHold) && (this.handleCount < ((int)(num * 0.9f))))
                    {
                        this.threshHold = num;
                    }
                }
                return false;
            }

            internal IntPtr Remove(IntPtr handle)
            {
                if (handle != IntPtr.Zero)
                {
                    lock (this)
                    {
                        this.handleCount--;
                        if (this.handleCount < 0)
                        {
                            this.handleCount = 0;
                        }
                    }
                }
                return handle;
            }
        }
    }
}
