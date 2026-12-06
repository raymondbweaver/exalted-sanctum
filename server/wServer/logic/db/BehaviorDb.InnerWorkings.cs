using wServer.logic.behaviors;
using wServer.logic.transitions;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ InnerWorkingsLogic = () => Behav()
            .Init("TM Calculation Start Signal",
                new State(
                    new State("listen",
                        new ChatTransition(4, "heard", "start")
                        ),
                    new State("heard",
                        new IwStart(),
                        new TimedTransition(0, "listen")
                        )
                    )
            );
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
