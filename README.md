<meta name="google-site-verification" content="tZgbB2s-hTI0IePQQRCjHqL_Vf0j_XJmehXAHJerrn4" />

# Microsoft Azure PowerShell Common

This repository contains common code used for Azure PowerShell cmdlets. This repository **does not** contain any cmdlets.

The primary repository for `Azure PowerShell` can be found [here](https://github.com/Azure/azure-powershell).

## Change Safety token acquisition

The shared `PolicyTokenAcquirer` uses API version `2026-07-01` for both SDK-based and AutoRest cmdlets. It derives the acquisition scope from the outgoing operation URI: resource-group operations use that resource group, and other subscription operations use that subscription. The original authority and operation payload are preserved; unsupported scopes fail explicitly rather than falling back to the current subscription.

A nonempty policy response without a token is reported as `RequestDisallowedByPolicy`, including the policy response details, and the original write is not sent. HTTP/service failures and empty or malformed responses remain acquisition errors. Token acquisition remains limited to PUT, POST, DELETE, and PATCH; inherited policy-token headers are removed from other methods.

## Reporting Issues and Feedback

### Issues

If you find any bugs when using the Azure PowerShell modules, please file an issue [here](https://github.com/Azure/azure-powershell/issues), making sure to fill out the provided template with the appropriate information.

Alternatively, be sure to check out the [Azure Support Community](https://azure.microsoft.com/en-us/support/forums/) if you have trouble with any of the cmdlets or Azure services.

### Feedback

If there is a feature you would like to see in Azure PowerShell, please use the [`Send-Feedback`](https://docs.microsoft.com/en-us/powershell/module/azurerm.profile/send-feedback) cmdlet, or file an issue [here](https://github.com/Azure/azure-powershell/issues), to send the team direct feedback.

## Contributing
For details on contributing to this repository, see the [contributing guide](CONTRIBUTING.md).
If you want to contribute to the cmdlet code, check the `Azure/azure-powerShell` repository [here](https://github.com/Azure/azure-powershell).

This project welcomes contributions and suggestions. Most contributions require you to agree to a Contributor License Agreement (CLA) declaring that you have the right to, and actually do, grant us the rights to use your contribution. For details, visit
https://cla.microsoft.com.

When you submit a pull request, a CLA-bot will automatically determine whether you need to provide a CLA and decorate the PR appropriately (e.g., label, comment). Simply follow the instructions provided by the bot. You will only need to do this once across all repositories using our CLA.

This project has adopted the [Microsoft Open Source Code of Conduct](https://opensource.microsoft.com/codeofconduct/). For more information see the [Code of Conduct FAQ](https://opensource.microsoft.com/codeofconduct/faq/) or contact [opencode@microsoft.com](mailto:opencode@microsoft.com) with any additional questions or comments.

## Learn More

* [Microsoft Azure Documentation](https://docs.microsoft.com/en-us/azure/)
* [PowerShell Documentation](https://docs.microsoft.com/en-us/powershell/)

---
_This project has adopted the [Microsoft Open Source Code of Conduct](https://opensource.microsoft.com/codeofconduct/). For more information see the [Code of Conduct FAQ](https://opensource.microsoft.com/codeofconduct/faq/) or contact [opencode@microsoft.com](mailto:opencode@microsoft.com) with any additional questions or comments._
