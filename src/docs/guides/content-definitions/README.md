# Understanding content definition stores

`Content Definitions` are a record of the `Content Types`, `Content Parts`, and `Content Fields` used by a tenant.

By default the `Content Definitions` are stored in the database.

When the `File Content Definition` feature is enabled it stores content definitions in a `ContentDefinition.json` file
at the root of each tenants `App_Data` folder, e.g. `App_Data/Sites/Default/ContentDefinition.json` for the default tenant.

The `File Content Definition` feature can be very useful during the `Development` phase of a project.

As you move your site to a `Production` phase you may wish to disable the feature and store the `Content Definitions` in the database.

To migrate your `ContentDefinition.json` file to the database use the following procedure:

## Step one - Create a deployment plan {#step-one-create-a-deployment-plan}

- Go to the **Tools → Deployments → Plans** menu
- Select _Add Deployment Plan_
- Name your deployment plan: 'Content Definitions'
- Select the 'Content Definitions' Deployment Plan
- Select _Add Step_
- Choose the _Update Content Definitions_ Step
- Check the _Include all content types and parts definitions._ checkbox
- Execute your Deployment Plan, and select the _File Download Target_

This will download a file called `ContentDefinitions.zip` to your computer.

## Step two - Disable the file content definition feature {#step-two-disable-the-file-content-definition-feature}

- Go to the **Tools → Features** menu
- Disable the Feature named `File Content Definition`

## Step three - Import your deployment plan {#step-three-import-your-deployment-plan}

- Go to the **Tools → Deployments → Package import** menu
- Choose the file you created in Step One, and select _Import_

## Summary

You just learnt how to create a `Deployment Plan` to migrate from the `File Content Definition` feature.

## Video

This video keeps the content definitions in the database or in a file.

<!-- video:content-definition-stores -->
<iframe width="560" height="315" src="https://www.youtube-nocookie.com/embed/ybiJ2vcaFKc" title="Content Definition Stores: Keep Types in the Database or a File" frameborder="0" allow="accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture" allowfullscreen></iframe>
