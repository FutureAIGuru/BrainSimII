//
// Copyright (c) Charles Simon. All rights reserved.
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
//

using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace BrainSimulator.Modules
{
    //Fires the neuron labeled "Out" with an inter-spike interval that ramps up and back down.
    //With the settings below the intervals (in ms) are:
    //   4 4 4 4  5 5 5 5  6 6 6 6  7 7 7 7  8 8 8 8  7 7 7 7  6 6 6 6  5 5 5 5  (repeat)
    //Connect Out to the neuron you want to drive.
    public class ModuleSpikeRamp : ModuleBase
    {
        //SETTINGS: edit these and rebuild.
        //[XmlIgnore] keeps them out of the saved network so these code values always apply.
        [XmlIgnore] public float[] PeriodsMs = { 4, 5, 6, 7, 8 };
        [XmlIgnore] public int SpikesPerStep = 4;
        [XmlIgnore] public bool RampBackDown = true; //after the last period, step back down (7,6,5) before repeating
        [XmlIgnore] public float GapMs = 0;          //extra silence added at the end of each sweep

        List<int> intervals = null; //cycles between consecutive spikes, one entry per spike, for one sweep
        int position = 0;           //which interval we are counting down
        int countdown = 1;          //cycles until the next spike

        public ModuleSpikeRamp()
        {
            minWidth = 1;
            maxWidth = 1;
            minHeight = 1;
            maxHeight = 1;
        }

        //called once per engine cycle
        public override void Fire()
        {
            Init();  //be sure to leave this here

            if (intervals == null) intervals = BuildIntervals();
            if (intervals.Count == 0) return;

            countdown--;
            if (countdown > 0) return;

            GetNeuron("Out")?.SetValue(1);

            countdown = intervals[position];
            position = (position + 1) % intervals.Count;
        }

        //Builds one sweep, e.g. periods 4,5,6 with ramp-down and 2 spikes per step => 4 4 5 5 6 6 5 5
        private List<int> BuildIntervals()
        {
            List<int> result = new();
            if (PeriodsMs == null || PeriodsMs.Length == 0 || SpikesPerStep < 1) return result;

            List<float> steps = new(PeriodsMs);
            if (RampBackDown)
                for (int i = PeriodsMs.Length - 2; i > 0; i--) //skip both ends so the ramp doesn't repeat them
                    steps.Add(PeriodsMs[i]);

            foreach (float periodMs in steps)
                for (int i = 0; i < SpikesPerStep; i++)
                    result.Add(MsToCycles(periodMs));

            if (GapMs > 0)
                result[^1] += MsToCycles(GapMs);
            return result;
        }

        //refractory 0 or 1 => 4ms/cycle, refractory 4 => 1ms/cycle
        private static int MsToCycles(float ms)
        {
            int refractory = MainWindow.theNeuronArray.RefractoryDelay;
            double msPerCycle = refractory <= 1 ? 4.0 : 4.0 / refractory;
            return Math.Max(1, (int)Math.Round(ms / msPerCycle));
        }

        //called when the module is added or "Initialize" is chosen from its context menu
        public override void Initialize()
        {
            ClearNeurons(false);
            AddLabel("Out");
            intervals = null; //rebuild (e.g. if the refractory setting changed)
            position = 0;
            countdown = 1;
        }
    }
}
