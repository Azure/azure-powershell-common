// ----------------------------------------------------------------------------------
//
// Copyright Microsoft Corporation
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
// http://www.apache.org/licenses/LICENSE-2.0
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.
// ----------------------------------------------------------------------------------

using Microsoft.Azure.Commands.Common.Authentication;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions;
using Microsoft.Azure.Commands.Common.Authentication.Abstractions.Interfaces;
using Microsoft.Azure.Commands.ResourceManager.Common.ArgumentCompleters;
using Microsoft.Azure.Management.Internal.Resources;
using Microsoft.Azure.Management.Internal.Resources.Models;
using Microsoft.Rest.Azure;
using Microsoft.Rest.Azure.OData;
using Moq;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Management.Automation;
using System.Management.Automation.Language;
using System.Management.Automation.Runspaces;
using System.Threading;
using Xunit;

namespace Microsoft.Azure.Commands.ResourceManager.Test
{
    [CollectionDefinition("AzureSession", DisableParallelization = true)]
    public class AzureSessionCollection
    {
    }

    [Collection("AzureSession")]
    public class ResourceNameCompleterUnitTests
    {
        [Theory]
        [InlineData("daily-alert", "DAI")]
        [InlineData("ops alert", "'ops al")]
        [InlineData("ops alert", "\"ops al")]
        [InlineData("team's alert", "'team''s")]
        [InlineData("team\u2019s alert", "team")]
        public void TabCompletionInsertsOneLiteralArgument(string name, string prefix)
        {
            const string resourceType = "Microsoft.Example/alerts";
            var resource = new GenericResource(id: $"/subscriptions/test/resourceGroups/group/providers/{resourceType}/{name}");
            var page = new Mock<IPage<GenericResource>>();
            page.Setup(p => p.GetEnumerator()).Returns(() => ((IEnumerable<GenericResource>)new[] { resource }).GetEnumerator());

            var operations = new Mock<IResourcesOperations>(MockBehavior.Strict);
            operations.Setup(o => o.ListWithHttpMessagesAsync(It.IsAny<ODataQuery<GenericResourceFilter>>(), null, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new AzureOperationResponse<IPage<GenericResource>> { Body = page.Object });
            using var client = new Mock<ResourceManagementClient> { CallBase = true }.Object;
            Mock.Get(client).Setup(c => c.Resources).Returns(operations.Object);
            var factory = new Mock<IClientFactory>(MockBehavior.Strict);
            factory.Setup(f => f.CreateArmClient<ResourceManagementClient>(It.IsAny<IAzureContext>(), AzureEnvironment.Endpoint.ResourceManager))
                .Returns(client);
            var session = new Mock<IAzureSession>();
            session.SetupGet(s => s.ClientFactory).Returns(factory.Object);

            IAzureSession previousSession;
            try
            {
                previousSession = AzureSession.Instance;
            }
            catch (InvalidOperationException)
            {
                previousSession = null;
            }

            AzureSession.Initialize(() => session.Object, overwrite: true);
            try
            {
                var state = InitialSessionState.CreateDefault2();
                state.Commands.Add(new SessionStateFunctionEntry("Test-ResourceCompletion", "param([string]$Name)"));
                using var runspace = RunspaceFactory.CreateRunspace(state);
                runspace.Open();
                using var shell = System.Management.Automation.PowerShell.Create();
                shell.Runspace = runspace;
                shell.AddCommand("Register-ArgumentCompleter")
                    .AddParameter("CommandName", "Test-ResourceCompletion")
                    .AddParameter("ParameterName", "Name")
                    .AddParameter("ScriptBlock", ResourceNameCompleterAttribute.CreateScriptBlock(resourceType, new[] { "ResourceGroupName" }))
                    .Invoke();
                Assert.Empty(shell.Streams.Error);
                shell.Commands.Clear();

                const string command = "Test-ResourceCompletion -Name ";
                string input = command + prefix;
                var completion = CommandCompletion.CompleteInput(input, input.Length, new Hashtable(), shell);
                var result = Assert.Single(completion.CompletionMatches);
                Assert.Equal(name, result.ListItemText);
                Assert.Equal(name, result.ToolTip);

                string completed = input.Remove(completion.ReplacementIndex, completion.ReplacementLength)
                    .Insert(completion.ReplacementIndex, result.CompletionText);
                var ast = Parser.ParseInput(completed, out _, out var errors);
                Assert.Empty(errors);
                var invocation = Assert.IsType<PipelineAst>(Assert.Single(ast.EndBlock.Statements));
                var commandAst = Assert.IsType<CommandAst>(Assert.Single(invocation.PipelineElements));
                Assert.Equal(3, commandAst.CommandElements.Count);
                var argument = Assert.IsType<StringConstantExpressionAst>(commandAst.CommandElements[2]);
                Assert.Equal(StringConstantType.SingleQuoted, argument.StringConstantType);
                Assert.Equal(name, argument.Value);
            }
            finally
            {
                AzureSession.Initialize(() => previousSession, overwrite: true);
            }
        }
    }
}
