using Assets._Game.Scripts.Infrastructure.Game;
using System;
using System.Threading.Tasks;

namespace Assets._Game.Scripts.Shared.Extensions
{
    public static class GlobalEventBusExtensions
    {
        /// <summary>
        /// Publishes a request that answers through a callback, and returns a task that completes with the answer.
        /// The task is already completed when the request is answered inside the publish call.
        /// </summary>
        /// <param name="createRequest">Builds the request around the callback that takes the answer; answers after the first are ignored.</param>
        public static Task<TResult> PublishAndWaitAsync<TRequest, TResult>(
            this IGlobalEventBus globalEventBus,
            Func<Action<TResult>, TRequest> createRequest)
            where TRequest : struct, IGlobalEvent
        {
            var completion = new TaskCompletionSource<TResult>();
            globalEventBus.Publish(createRequest(result => completion.TrySetResult(result)));
            return completion.Task;
        }
    }
}
