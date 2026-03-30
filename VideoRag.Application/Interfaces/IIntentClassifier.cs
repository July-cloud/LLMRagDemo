using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VideoRag.Application.Common;

namespace VideoRag.Application.Interfaces
{
    public interface IIntentClassifier
    {
        Task<QuestionIntent> ClassifyAsync(
            string question,
            CancellationToken cancellationToken);
    }
}
