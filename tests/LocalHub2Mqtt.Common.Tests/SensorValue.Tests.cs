using Microsoft.VisualStudio.TestTools.UnitTesting;
using LocalHub2Mqtt;
using System.Threading;

namespace Tests;

[TestClass]
public class SensorValue_Tests {

    [TestMethod]
    public void SensorValue_Create() {
        var sensor = new SensorValue<int>();
        Assert.IsNull(sensor.GetValue());
    }


    [TestMethod]
    public void SensorValue_SetYL() {
        var sensor = new SensorValue<int>();
        sensor.SetYLValue(1);
        Assert.AreEqual(1, sensor.GetValue());
        Assert.IsNull(sensor.GetHAValue());
        Assert.AreEqual(1, sensor.GetYLValue());
    }

    [TestMethod]
    public void SensorValue_SetYLHA() {
        var sensor = new SensorValue<int>();
        sensor.SetYLValue(1);
        sensor.SetHAValue(2);
        Assert.AreEqual(2, sensor.GetValue());
        Assert.AreEqual(2, sensor.GetHAValue());
        Assert.AreEqual(1, sensor.GetYLValue());
    }

    [TestMethod]
    public void SensorValue_SetHA() {
        var sensor = new SensorValue<int>();
        sensor.SetHAValue(2);
        Assert.AreEqual(2, sensor.GetValue());
        Assert.AreEqual(2, sensor.GetHAValue());
        Assert.IsNull(sensor.GetYLValue());
    }

    [TestMethod]
    public void SensorValue_SetHAYL() {
        var sensor = new SensorValue<int>();
        sensor.SetHAValue(2);
        sensor.SetYLValue(1);
        Assert.AreEqual(1, sensor.GetValue());
        Assert.AreEqual(2, sensor.GetHAValue());
        Assert.AreEqual(1, sensor.GetYLValue());
    }


    [TestMethod]
    public void UuidSensorValue_EventsYL() {
        int eventCounter = 0, eventCounterHA = 0, eventCounterYL = 0;
        var sensor = new SensorValue<int>();
        sensor.ValueUpdated += (e) => { eventCounter++; };
        sensor.HAValueUpdated += (e) => { eventCounterHA++; };
        sensor.YLValueUpdated += (e) => { eventCounterYL++; };

        sensor.SetYLValue(1);
        Thread.Sleep(1000);  // wait for events to trigger

        Assert.AreEqual(1, eventCounter);
        Assert.AreEqual(0, eventCounterHA);
        Assert.AreEqual(1, eventCounterYL);
    }

    [TestMethod]
    public void UuidSensorValue_EventsHA() {
        int eventCounter = 0, eventCounterHA = 0, eventCounterYL = 0;
        var sensor = new SensorValue<int>();
        sensor.ValueUpdated += (e) => { eventCounter++; };
        sensor.HAValueUpdated += (e) => { eventCounterHA++; };
        sensor.YLValueUpdated += (e) => { eventCounterYL++; };

        sensor.SetHAValue(2);
        Thread.Sleep(1000);  // wait for events to trigger

        Assert.AreEqual(1, eventCounter);
        Assert.AreEqual(1, eventCounterHA);
        Assert.AreEqual(0, eventCounterYL);
    }

    [TestMethod]
    public void UuidSensorValue_EventsYLHA() {
        int eventCounter = 0, eventCounterHA = 0, eventCounterYL = 0;
        var sensor = new SensorValue<int>();
        sensor.ValueUpdated += (e) => { eventCounter++; };
        sensor.HAValueUpdated += (e) => { eventCounterHA++; };
        sensor.YLValueUpdated += (e) => { eventCounterYL++; };

        sensor.SetYLValue(1);
        sensor.SetHAValue(2);
        Thread.Sleep(100);  // wait for events to trigger

        Assert.AreEqual(2, eventCounter);
        Assert.AreEqual(1, eventCounterHA);
        Assert.AreEqual(1, eventCounterYL);
    }

    [TestMethod]
    public void UuidSensorValue_EventsHAYL() {
        int eventCounter = 0, eventCounterHA = 0, eventCounterYL = 0;
        var sensor = new SensorValue<int>();
        sensor.ValueUpdated += (e) => { eventCounter++; };
        sensor.HAValueUpdated += (e) => { eventCounterHA++; };
        sensor.YLValueUpdated += (e) => { eventCounterYL++; };

        sensor.SetHAValue(2);
        sensor.SetYLValue(1);
        Thread.Sleep(100);  // wait for events to trigger

        Assert.AreEqual(2, eventCounter);
        Assert.AreEqual(1, eventCounterHA);
        Assert.AreEqual(1, eventCounterYL);
    }

    [TestMethod]
    public void UuidSensorValue_EventsNoRaiseOnNoChangeYL() {
        int eventCounter = 0, eventCounterHA = 0, eventCounterYL = 0;
        var sensor = new SensorValue<int>();
        sensor.ValueUpdated += (e) => { eventCounter++; };
        sensor.HAValueUpdated += (e) => { eventCounterHA++; };
        sensor.YLValueUpdated += (e) => { eventCounterYL++; };

        sensor.SetYLValue(1);
        sensor.SetYLValue(2);
        sensor.SetYLValue(2);
        Thread.Sleep(100);  // wait for events to trigger

        Assert.AreEqual(2, eventCounter);
        Assert.AreEqual(0, eventCounterHA);
        Assert.AreEqual(2, eventCounterYL);
    }

    [TestMethod]
    public void UuidSensorValue_EventsNoRaiseOnNoChangeHA() {
        int eventCounter = 0, eventCounterHA = 0, eventCounterYL = 0;
        var sensor = new SensorValue<int>();
        sensor.ValueUpdated += (e) => { eventCounter++; };
        sensor.HAValueUpdated += (e) => { eventCounterHA++; };
        sensor.YLValueUpdated += (e) => { eventCounterYL++; };

        sensor.SetHAValue(1);
        sensor.SetHAValue(2);
        sensor.SetHAValue(2);
        Thread.Sleep(100);  // wait for events to trigger

        Assert.AreEqual(2, eventCounter);
        Assert.AreEqual(2, eventCounterHA);
        Assert.AreEqual(0, eventCounterYL);
    }

    [TestMethod]
    public void UuidSensorValue_EventsNoRaiseOnNoChangeYLHA() {
        int eventCounter = 0, eventCounterHA = 0, eventCounterYL = 0;
        var sensor = new SensorValue<int>();
        sensor.ValueUpdated += (e) => { eventCounter++; };
        sensor.HAValueUpdated += (e) => { eventCounterHA++; };
        sensor.YLValueUpdated += (e) => { eventCounterYL++; };

        sensor.SetYLValue(1);
        sensor.SetYLValue(2);
        sensor.SetYLValue(2);
        sensor.SetHAValue(1);
        sensor.SetHAValue(2);
        sensor.SetHAValue(2);
        Thread.Sleep(100);  // wait for events to trigger

        Assert.AreEqual(4, eventCounter);
        Assert.AreEqual(2, eventCounterHA);
        Assert.AreEqual(2, eventCounterYL);
    }

}
