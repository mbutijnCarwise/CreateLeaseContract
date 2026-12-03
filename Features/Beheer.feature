@cw2
Feature: Beheer
  In order to manage the system effectively
  As an administrator
  I want to have access to the beheer functionalities

  Background:
    Given CW2 is started and logged in as user BEHEER in administration CW2

  Scenario: 01. Access beheer functionalities
    When I navigate to Beheer in the modules
    Then the window heading Beheer · Stambestanden is shown